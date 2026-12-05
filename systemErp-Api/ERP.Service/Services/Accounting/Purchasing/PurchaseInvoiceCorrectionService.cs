using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.CarShowroom;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// مستند تصحيح فاتورة المشتريات المرحّلة. لا يعكس الفاتورة ولا يغيّر قيدها ولا حركتها: يعالج الفرق وحده بتاريخ التصحيح وقيد مستقل.
/// - تصحيح السعر/الخصم (والضريبة بإشعار المورد): الفرق على الكمية الصافية بعد المرتجعات؛ تتغير تكلفة حركة الشراء الأصلية ويُعاد بناء الصنف
///   بطريقة التكلفة الفعلية (<see cref="InventoryCostAdjustment"/>)، فما تغيّر في المخزون الباقي على حساب مخزونه، والباقي (حصة ما خرج)
///   على تكلفة المبيعات أو فرق السعر، وفي الجرد الدوري على المشتريات. المورد (أو حساب التسوية) بالفرق كله.
/// - نقل مراكز التكلفة: قيد إعادة تصنيف على الحساب نفسه بين المركزين، صافي كل حساب صفر.
/// - زيادة الكمية: فاتورة مشتريات تكميلية تُرحَّل بالمسار المعتاد وتُربط بالتصحيح.
/// </summary>
public class PurchaseInvoiceCorrectionService : IPurchaseInvoiceCorrectionService
{
    public const string PostSource = "purchase_invoice_correction";
    public const string CancelSource = "purchase_invoice_correction_cancel";
    private const string NumberKey = "purchase_invoice_correction";

    private readonly ErpDbContext _db;
    private readonly ITransactionRunner _tx;
    private readonly INumberSequenceService _numbers;
    private readonly ICurrentUser _user;
    private readonly IAuditService _audit;
    private readonly IAccountingPostingService _posting;
    private readonly IPeriodLock _periods;
    private readonly IPermissionService _permissions;
    private readonly IPurchaseInvoiceService _purchases;

    public PurchaseInvoiceCorrectionService(ErpDbContext db, ITransactionRunner tx, INumberSequenceService numbers, ICurrentUser user, IAuditService audit,
        IAccountingPostingService posting, IPeriodLock periods, IPermissionService permissions, IPurchaseInvoiceService purchases)
    {
        _db = db; _tx = tx; _numbers = numbers; _user = user; _audit = audit; _posting = posting; _periods = periods;
        _permissions = permissions; _purchases = purchases;
    }

    private IQueryable<PurchaseInvoiceCorrection> Corrections => _db.Set<PurchaseInvoiceCorrection>().Include(c => c.Lines);

    private string? UserName => _user.Email ?? _user.Name;

    // ---------- القراءة ----------

    public async Task<PagedResult<PurchaseInvoiceCorrectionDto>> ListAsync(PaginationParams p, Guid? invoiceId, CancellationToken ct = default)
    {
        var q = _db.Set<PurchaseInvoiceCorrection>().AsNoTracking().AsQueryable();
        if (invoiceId.HasValue) q = q.Where(c => c.OriginalInvoiceId == invoiceId);
        if (Enum.TryParse<PurchaseCorrectionStatus>(p.Status, true, out var status)) q = q.Where(c => c.Status == status);
        if (p.StartDate.HasValue) q = q.Where(c => c.Date >= p.StartDate);
        if (p.EndDate.HasValue) q = q.Where(c => c.Date <= p.EndDate);
        if (!string.IsNullOrWhiteSpace(p.SearchTerm))
        {
            var t = p.SearchTerm.Trim();
            q = q.Where(c => c.CorrectionNumber.Contains(t) || c.OriginalInvoiceNumber.Contains(t)
                || (c.SupplierName != null && c.SupplierName.Contains(t)) || (c.SupplierNoteNumber != null && c.SupplierNoteNumber.Contains(t)));
        }
        var total = await q.CountAsync(ct);
        var items = await q.Include(c => c.Lines).OrderByDescending(c => c.Date).ThenByDescending(c => c.CorrectionNumber)
            .Skip((p.NormalizedPage - 1) * p.NormalizedSize).Take(p.NormalizedSize).ToListAsync(ct);
        return new PagedResult<PurchaseInvoiceCorrectionDto>
        {
            Items = items.Select(ToDto).ToList(), TotalCount = total, PageNumber = p.NormalizedPage, PageSize = p.NormalizedSize,
        };
    }

    public async Task<PurchaseInvoiceCorrectionDto> GetAsync(Guid id, CancellationToken ct = default)
        => ToDto(await Corrections.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound));

    public async Task<PurchaseInvoiceCorrectionImpactDto> ImpactAsync(Guid invoiceId, CancellationToken ct = default)
    {
        var invoice = await LoadInvoiceAsync(invoiceId, ct);
        await PurchaseCorrections.ApplyPostedAsync(_db, invoice, ct);
        var reason = IneligibleReason(invoice);
        var returned = await PurchaseCorrections.ReturnedPerLineAsync(_db, invoice, ct);
        var priced = Price(invoice, invoice.Lines.ToList(), invoice.InvoiceDiscount);

        // ما استُهلك من حركة شراء كل سطر: الكمية − المتبقي في طبقتها (كل الطرق تستهلك الطبقات بترتيبها)
        var consumed = new Dictionary<Guid, decimal>();
        if (invoice.Status == "posted" && !invoice.DeliveryDeferred)
        {
            var stockLines = invoice.Items.Where(InvoiceLineStock.MovesItself).ToList();
            if (stockLines.Count > 0)
            {
                try
                {
                    foreach (var (lineId, m) in await InventoryCostAdjustment.PurchaseMovementsAsync(_db, stockLines.Select(l => l.Id), Messages.PurchaseCorrectionMovementMissing, ct))
                        consumed[lineId] = m.Quantity - m.RemainingQuantity;
                }
                catch (ConflictException) { /* فاتورة قديمة بلا حركة مطابقة: يُعرض المتاح وحده */ }
            }
        }
        var sites = invoice.Items.Select(l => TradeInvoiceEngine.SiteOf(invoice, l)).OfType<Guid>().Distinct().ToList();
        var siteNames = await _db.Set<Warehouse>().AsNoTracking().Where(w => sites.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => w.NameAr, ct);
        var corrections = await _db.Set<PurchaseInvoiceCorrection>().AsNoTracking().Where(c => c.OriginalInvoiceId == invoiceId)
            .OrderBy(c => c.CreatedAt).ToListAsync(ct);
        var hasLater = invoice.Status == "posted" && await PurchaseCorrections.HasLaterMovementsAsync(_db, invoice, ct);
        var openDraft = corrections.FirstOrDefault(c => c.Status == PurchaseCorrectionStatus.Draft);

        var dto = new PurchaseInvoiceCorrectionImpactDto
        {
            InvoiceId = invoice.Id, InvoiceNumber = invoice.InvoiceNumber, IssueDate = invoice.IssueDate, SupplierName = invoice.PartyName,
            CurrencyCode = invoice.CurrencyCode, ExchangeRate = Fx(invoice), PricingMethod = invoice.PricingMethod, InvoiceDiscount = invoice.InvoiceDiscount,
            HasSupplierAccount = await SupplierAccountAsync(invoice, ct) != null,
            CanCorrect = reason == null, CannotCorrectReason = reason, HasLaterMovements = hasLater,
            CanFullEdit = invoice.Status == "posted" && !hasLater && corrections.All(c => c.Status == PurchaseCorrectionStatus.Cancelled),
            OpenDraftId = openDraft?.Id, OpenDraftNumber = openDraft?.CorrectionNumber,
            Corrections = corrections.Select(c => new PurchaseInvoiceCorrectionSummaryDto
            {
                Id = c.Id, CorrectionNumber = c.CorrectionNumber, Type = c.Type, Status = c.Status, Date = c.Date, TotalDifference = c.TotalDifference,
                SupplementaryInvoiceNumber = c.SupplementaryInvoiceNumber,
            }).ToList(),
        };
        var lines = invoice.Items.OrderBy(l => l.CreatedAt).ToList();
        foreach (var line in lines)
        {
            var site = TradeInvoiceEngine.SiteOf(invoice, line);
            var factor = InvoiceLineStock.Factor(line);
            var available = site is Guid s && InvoiceLineStock.MovesItself(line) ? await WarehouseStocks.QuantityAsync(_db, line.ItemId, s, ct) : 0;
            var pl = priced.Lines[invoice.Items.ToList().IndexOf(line)];
            dto.Lines.Add(new PurchaseInvoiceCorrectionImpactLineDto
            {
                LineId = line.Id, ItemId = line.ItemId, ItemName = line.ItemName, Unit = line.Unit, UnitFactor = factor,
                WarehouseId = site, WarehouseName = site is Guid w ? siteNames.GetValueOrDefault(w) : null, CostCenterId = line.CostCenterId,
                IsStockLine = InvoiceLineStock.MovesItself(line), Locked = IsLocked(line),
                Quantity = line.Quantity, ReturnedQuantity = returned.GetValueOrDefault(line.Id),
                NetQuantity = line.Quantity - returned.GetValueOrDefault(line.Id),
                ConsumedQuantity = Math.Round(consumed.GetValueOrDefault(line.Id) / factor, 4),
                AvailableQuantity = Math.Round(available / factor, 4),
                UnitPrice = line.UnitPrice, Discount = line.Discount, VatRate = line.VatRate, VatAmount = pl.VatAmount, TotalBeforeVat = pl.Net,
            });
        }
        return dto;
    }

    public async Task<PurchaseInvoiceCorrectionDto> PreviewAsync(SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default)
        => ToDto(await BuildAsync(dto, ct));

    // ---------- المسودة ----------

    public Task<PurchaseInvoiceCorrectionDto> CreateAsync(SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var correction = await BuildAsync(dto, token);
            await EnsureNoOtherDraftAsync(correction.OriginalInvoiceId, null, token);
            correction.CorrectionNumber = await _numbers.NextAsync(NumberKey, "PIC-", token);
            correction.CreatedBy = UserName;
            _db.Add(correction);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PURCHASE_CORRECTION_CREATED", nameof(PurchaseInvoiceCorrection), correction.Id.ToString(),
                $"{correction.CorrectionNumber} ({DescribeType(correction.Type)}) على فاتورة المشتريات {correction.OriginalInvoiceNumber}: {correction.Reason}", token);
            return await GetAsync(correction.Id, token);
        }, ct);

    public Task<PurchaseInvoiceCorrectionDto> UpdateAsync(Guid id, SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var correction = await Corrections.FirstOrDefaultAsync(c => c.Id == id, token) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
            if (correction.Status != PurchaseCorrectionStatus.Draft) throw new ConflictException(Messages.PurchaseCorrectionNotDraft);
            // الفاتورة لا تتغير بتعديل المسودة
            dto.OriginalInvoiceId = correction.OriginalInvoiceId;
            Replace(correction, await BuildAsync(dto, token));
            await _db.SaveChangesAsync(token);
            return await GetAsync(id, token);
        }, ct);

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var correction = await Corrections.FirstOrDefaultAsync(c => c.Id == id, token) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
            if (correction.Status != PurchaseCorrectionStatus.Draft) throw new ConflictException(Messages.PurchaseCorrectionNotDraft);
            _db.RemoveRange(correction.Lines);
            _db.Remove(correction);
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PURCHASE_CORRECTION_DELETED", nameof(PurchaseInvoiceCorrection), id.ToString(), correction.CorrectionNumber, token);
        }, ct);

    // ---------- الترحيل والإلغاء ----------

    public async Task<PurchaseInvoiceCorrectionJournalDto> PreviewJournalAsync(Guid id, CancellationToken ct = default)
    {
        if (_db.Database.CurrentTransaction != null) throw new ConflictException(Messages.PurchaseCorrectionPreviewUnavailable);
        var draft = await Corrections.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
        if (draft.Status != PurchaseCorrectionStatus.Draft) throw new ConflictException(Messages.PurchaseCorrectionNotDraft);
        if (draft.Type == PurchaseCorrectionType.SupplementaryQuantity)
        {
            // زيادة الكمية: قيد الفاتورة التكميلية بمعاينة الفواتير نفسها (تعزل معاينتها في معاملتها)
            var rebuilt = await BuildAsync(ToSaveDto(draft), ct);
            rebuilt.CorrectionNumber = draft.CorrectionNumber;
            return new PurchaseInvoiceCorrectionJournalDto { SupplementaryJournal = await _purchases.PreviewJournalAsync(await SupplementaryRequestAsync(rebuilt, ct), ct) };
        }
        // محاكاة الترحيل نفسه في معاملة تُلغى دائماً: القيد والأثر كما سيكونان الآن، بلا أي حفظ
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var correction = await Corrections.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
            if (correction.Status != PurchaseCorrectionStatus.Draft) throw new ConflictException(Messages.PurchaseCorrectionNotDraft);
            return await PostCoreAsync(correction, simulate: true, ct);
        }
        finally
        {
            await tx.RollbackAsync(CancellationToken.None);
            _db.ChangeTracker.Clear();
        }
    }

    public Task<PurchaseInvoiceCorrectionDto> PostAsync(Guid id, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            // حجز المسودة بتحديث مشروط يقفل صفّها حتى نهاية المعاملة: طلب ترحيل متزامن ينتظره ثم يجدها مرحّلة فيُرفض، فلا يُنفَّذ التصحيح مرتين
            var claimed = await _db.Set<PurchaseInvoiceCorrection>().Where(c => c.Id == id && c.Status == PurchaseCorrectionStatus.Draft)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.UpdatedAt, DateTime.UtcNow), token);
            var correction = await Corrections.FirstOrDefaultAsync(c => c.Id == id, token) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
            if (claimed != 1 || correction.Status != PurchaseCorrectionStatus.Draft) throw new ConflictException(Messages.PurchaseCorrectionNotDraft);

            var before = Snapshot(correction);
            await PostCoreAsync(correction, simulate: false, token);
            correction.Status = PurchaseCorrectionStatus.Posted;
            correction.PostedAt = DateTime.UtcNow; correction.PostedBy = UserName;
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PURCHASE_CORRECTION_POSTED", nameof(PurchaseInvoiceCorrection), correction.Id.ToString(),
                $"{correction.CorrectionNumber} ({DescribeType(correction.Type)}) على فاتورة المشتريات {correction.OriginalInvoiceNumber} بتاريخ {correction.Date:yyyy-MM-dd}: "
                + $"الفرق {correction.TotalDifference:0.00} {correction.CurrencyCode} (مخزون {correction.InventoryAmount:0.00}، {correction.ExpensedAccountCode ?? "-"} {correction.ExpensedAmount:0.00})"
                + (correction.SupplementaryInvoiceNumber != null ? $"، فاتورة تكميلية {correction.SupplementaryInvoiceNumber}" : string.Empty)
                + $" — {correction.Reason}. قبل/بعد: {before}", token);
            return await GetAsync(id, token);
        }, ct);

    public Task<PurchaseInvoiceCorrectionDto> CancelAsync(Guid id, CancelPurchaseInvoiceCorrectionDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            if (string.IsNullOrWhiteSpace(dto.Reason)) throw new ValidationFailedException(Messages.PurchaseCorrectionCancelReasonRequired);
            var correction = await Corrections.FirstOrDefaultAsync(c => c.Id == id, token) ?? throw new NotFoundException(Messages.PurchaseCorrectionNotFound);
            if (correction.Status == PurchaseCorrectionStatus.Cancelled) throw new ConflictException(Messages.PurchaseCorrectionAlreadyCancelled);
            if (correction.Status == PurchaseCorrectionStatus.Posted)
            {
                if (correction.Type == PurchaseCorrectionType.SupplementaryQuantity)
                    throw new ConflictException(string.Format(Messages.PurchaseCorrectionSupplementaryNoCancel, correction.SupplementaryInvoiceNumber));
                await EnsureCancellableAsync(correction, token);
                var date = SaudiTime.Today;
                await _periods.EnsureOpenAsync(date, token);
                var accounts = await PostingAccounts.SettingsAsync(_db, token);
                List<PostingLine> lines;
                if (correction.Type == PurchaseCorrectionType.PriceAdjustment)
                {
                    // تُعاد تكلفة الحركات بما تغيّرت به تماماً، والقيد المعاكس يُحسب بأثر ذلك الآن (قد خرج من المخزون بعد الترحيل ما كان باقياً)
                    var increases = correction.Lines.Where(l => l.StockMovementId.HasValue && l.BaseUnitCostDelta != 0)
                        .GroupBy(l => l.StockMovementId!.Value).ToDictionary(g => g.Key, g => -g.Sum(l => l.BaseUnitCostDelta));
                    var valueChange = new Dictionary<Guid, decimal>();
                    if (increases.Count > 0)
                        valueChange = (await InventoryCostAdjustment.ApplyAsync(_db, increases, correction.CorrectionNumber,
                            $"إلغاء تصحيح فاتورة مشتريات {correction.CorrectionNumber}", correction.Id, token)).ValueChange;
                    lines = (await PriceLinesAsync(correction, valueChange, accounts, date, sign: -1, token)).Lines;
                }
                else lines = await ReclassLinesAsync(correction, accounts, date, sign: -1, token);
                if (lines.Count > 0)
                {
                    lines = await DefaultAccounts.EnsureAsync(_db, lines, token);
                    var posted = await _posting.PostAsync(new GenericPostingRequest
                    {
                        Date = date, Description = $"إلغاء تصحيح فاتورة مشتريات {correction.CorrectionNumber} - {correction.OriginalInvoiceNumber}",
                        SourceType = CancelSource, SourceId = correction.Id, SourceNumber = correction.CorrectionNumber, Lines = lines,
                    }, token);
                    correction.CancelJournalEntryId = posted.JournalEntryId;
                }
            }
            correction.Status = PurchaseCorrectionStatus.Cancelled;
            correction.CancelledAt = DateTime.UtcNow; correction.CancelledBy = UserName; correction.CancelReason = dto.Reason.Trim();
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("PURCHASE_CORRECTION_CANCELLED", nameof(PurchaseInvoiceCorrection), correction.Id.ToString(),
                $"{correction.CorrectionNumber} على فاتورة المشتريات {correction.OriginalInvoiceNumber}: {correction.CancelReason}", token);
            return await GetAsync(id, token);
        }, ct);

    /// <summary>
    /// تنفيذ التصحيح (أو محاكاته): قفل الفاتورة، إعادة بنائه على حالها الآن، ثم أثره بحسب نوعه وقيده. المحاكاة لا ترحّل قيداً ولا تنشئ فاتورة.
    /// </summary>
    private async Task<PurchaseInvoiceCorrectionJournalDto> PostCoreAsync(PurchaseInvoiceCorrection correction, bool simulate, CancellationToken ct)
    {
        await _periods.EnsureOpenAsync(correction.Date, ct);
        // قفل صف الفاتورة حتى نهاية المعاملة: يتسلسل مع تعديلها وحذفها والتصحيحات الأخرى عليها
        var locked = await _db.Set<PurchaseInvoice>().Where(i => i.Id == correction.OriginalInvoiceId && i.Status == "posted")
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.UpdatedAt, DateTime.UtcNow), ct);
        if (locked != 1) throw new ConflictException(string.Format(Messages.PurchaseCorrectionInvoiceInvalid, correction.OriginalInvoiceNumber));
        // المرتجعات والتصحيحات بعد حفظ المسودة تغيّر الكمية الصافية والأسعار السارية: يُعاد البناء الآن
        Replace(correction, await BuildAsync(ToSaveDto(correction), ct));
        await _db.SaveChangesAsync(ct);

        var result = new PurchaseInvoiceCorrectionJournalDto();
        var accounts = await PostingAccounts.SettingsAsync(_db, ct);
        List<PostingLine> lines = new();
        switch (correction.Type)
        {
            case PurchaseCorrectionType.PriceAdjustment:
            {
                var stockLines = correction.Lines.Where(l => l.IsStockLine && l.OriginalLineId.HasValue && l.BaseUnitCostDelta != 0).ToList();
                var effect = new Dictionary<Guid, decimal>();
                if (stockLines.Count > 0)
                {
                    var movements = await InventoryCostAdjustment.PurchaseMovementsAsync(_db, stockLines.Select(l => l.OriginalLineId!.Value),
                        Messages.PurchaseCorrectionMovementMissing, ct);
                    foreach (var l in stockLines) l.StockMovementId = movements[l.OriginalLineId!.Value].Id;
                    var increases = stockLines.GroupBy(l => l.StockMovementId!.Value).ToDictionary(g => g.Key, g => g.Sum(l => l.BaseUnitCostDelta));
                    effect = (await InventoryCostAdjustment.ApplyAsync(_db, increases, correction.CorrectionNumber,
                        $"تصحيح فاتورة مشتريات {correction.CorrectionNumber} ({correction.OriginalInvoiceNumber})", correction.Id, ct)).ValueChange;
                }
                var priced = await PriceLinesAsync(correction, effect, accounts, correction.Date, sign: 1, ct);
                lines = priced.Lines;
                correction.InventoryAmount = priced.Inventory; correction.ExpensedAmount = priced.Expensed;
                (correction.ExpensedAccountCode, correction.ExpensedAccountId) = (priced.ExpensedAccount?.Code, priced.ExpensedAccount?.Id);
                break;
            }
            case PurchaseCorrectionType.CostCenterReclass:
                lines = await ReclassLinesAsync(correction, accounts, correction.Date, sign: 1, ct);
                break;
            case PurchaseCorrectionType.SupplementaryQuantity:
            {
                // المحاكاة لا تصل هنا (معاينة الفواتير تعزل نفسها في معاملتها): PreviewJournalAsync يعالج هذا النوع قبلها
                if (simulate) break;
                var created = await _purchases.CreateAsync(await SupplementaryRequestAsync(correction, ct), ct);
                if (created.Status != "posted") throw new ConflictException(Messages.PurchaseCorrectionSupplementaryNotPosted);
                (correction.SupplementaryInvoiceId, correction.SupplementaryInvoiceNumber) = (created.Id, created.InvoiceNumber);
                break;
            }
        }

        if (lines.Count > 0)
        {
            lines = await DefaultAccounts.EnsureAsync(_db, lines, ct);
            if (!simulate)
            {
                var posted = await _posting.PostAsync(new GenericPostingRequest
                {
                    Date = correction.Date, SourceType = PostSource, SourceId = correction.Id, SourceNumber = correction.CorrectionNumber, Lines = lines,
                    Description = $"تصحيح فاتورة مشتريات {correction.OriginalInvoiceNumber} ({DescribeType(correction.Type)}) - {correction.SupplierName}",
                }, ct);
                correction.JournalEntryId = posted.JournalEntryId;
            }
        }
        await _db.SaveChangesAsync(ct);

        var codes = lines.Select(l => l.AccountCode).Distinct().ToList();
        var names = await _db.Set<Account>().AsNoTracking().Where(a => codes.Contains(a.Code)).ToDictionaryAsync(a => a.Code, a => a.NameAr, ct);
        result.InventoryAmount = correction.InventoryAmount; result.ExpensedAmount = correction.ExpensedAmount; result.ExpensedAccountCode = correction.ExpensedAccountCode;
        result.Lines = lines.Select(l => new PurchaseInvoiceCorrectionJournalLineDto
        {
            AccountCode = l.AccountCode, AccountName = names.GetValueOrDefault(l.AccountCode), Debit = l.Debit, Credit = l.Credit, CostCenterId = l.CostCenterId,
        }).ToList();
        return result;
    }

    private sealed record PricedLines(List<PostingLine> Lines, decimal Inventory, decimal Expensed, AccountRef? ExpensedAccount);

    /// <summary>
    /// قيد تصحيح السعر (sign = 1) أو إلغائه (sign = -1). موجب = مدين. المخزون بتغيّر قيمة أصنافه الفعلي موزعاً على حسابات مواقعها، وما بقي من
    /// تكلفة أسطر الصنف (حصة ما خرج) على تكلفة مبيعات موقع السطر، أو فرق السعر حين لا تمتص الطريقة السعر، والجرد الدوري كله على المشتريات.
    /// بنود الخدمات على المشتريات الخدمية، والضريبة بإشعار المورد، والمورد (أو حساب التسوية) بالفرق كله.
    /// </summary>
    private async Task<PricedLines> PriceLinesAsync(PurchaseInvoiceCorrection c, Dictionary<Guid, decimal> valueChange, AccountingSettings accounts,
        DateTime date, int sign, CancellationToken ct)
    {
        var fx = c.ExchangeRate <= 0 ? 1 : c.ExchangeRate;
        var amounts = new Dictionary<(AccountRef Account, Guid? Center), decimal>();
        void Add(AccountRef account, Guid? center, decimal amount) { if (amount != 0) amounts[(account, center)] = amounts.GetValueOrDefault((account, center)) + amount; }

        var baseOf = c.Lines.ToDictionary(l => l.Id, l => DocumentPricing.Round(l.NetDifference * fx));
        var baseNet = baseOf.Values.Sum();
        var baseVat = c.AdjustVat ? c.Lines.Sum(l => DocumentPricing.Round(l.VatDifference * fx)) : 0;
        decimal inventory = 0, expensed = 0;
        AccountRef? expensedAccount = null;
        var expensedTotals = new Dictionary<AccountRef, decimal>();

        var stockLines = c.Lines.Where(l => l.IsStockLine).ToList();
        if (accounts.IsPeriodic(date))
        {
            // الدوري: لا يُمس حساب المخزون داخل الفترة؛ فرق التكلفة مشتريات تظهر في بضاعة آخر المدة
            var purchases = accounts.PurchasesRef();
            foreach (var l in stockLines) Add(purchases, l.CostCenterId, sign * baseOf[l.Id]);
            expensed = sign * stockLines.Sum(l => baseOf[l.Id]);
            if (expensed != 0) { expensedAccount = purchases; expensedTotals[purchases] = expensed; }
        }
        else if (stockLines.Count > 0)
        {
            var centers = stockLines.Select(l => l.CostCenterId).Distinct().ToList();
            var commonCenter = centers.Count == 1 ? centers[0] : null;
            foreach (var (account, amount) in await InventoryValuation.ByAccountAsync(_db, accounts, valueChange.Select(v => (v.Key, v.Value)), ct))
            {
                Add(account, commonCenter, amount);
                inventory += amount;
            }
            var policy = await _db.Set<CostingPolicy>().AsNoTracking().FirstOrDefaultAsync(ct) ?? new CostingPolicy();
            // الطريقة لا تمتص السعر (معيارية، آخر شراء، أو تحديث التكلفة عند الشراء موقوف): الفرق انحراف كما رُحّل عند الشراء
            var toVariance = policy.Method is CostingMethod.Standard or CostingMethod.LastPurchase || !policy.RecalculateOnNewPurchase;
            var variance = toVariance ? await PostingAccounts.PurchaseVarianceRefAsync(_db, ct) : (AccountRef?)null;
            foreach (var item in stockLines.GroupBy(l => l.ItemId))
            {
                var itemLines = item.ToList();
                var rest = sign * itemLines.Sum(l => baseOf[l.Id]) - valueChange.GetValueOrDefault(item.Key);
                var weights = itemLines.Select(l => Math.Abs(baseOf[l.Id])).ToList();
                // التوزيع بالقيمة المطلقة ثم بإشارة الباقي (الموزّع لا يقبل السالب)
                var shares = rest == 0 ? new decimal[itemLines.Count]
                    : weights.Sum() > 0 ? ChargeAllocator.Allocate(Math.Abs(rest), weights).Select(s => Math.Sign(rest) * s).ToArray()
                    : itemLines.Select((_, i) => i == 0 ? rest : 0m).ToArray();
                for (var i = 0; i < itemLines.Count; i++)
                {
                    if (shares[i] == 0) continue;
                    var account = variance ?? (await PostingAccounts.SiteRefsAsync(_db, itemLines[i].WarehouseId, ct)).Cogs ?? accounts.CogsRef();
                    Add(account, itemLines[i].CostCenterId, shares[i]);
                    expensedTotals[account] = expensedTotals.GetValueOrDefault(account) + shares[i];
                    expensed += shares[i];
                }
            }
            expensedAccount = expensedTotals.OrderByDescending(e => Math.Abs(e.Value)).Select(e => (AccountRef?)e.Key).FirstOrDefault();
        }

        var services = c.Lines.Where(l => !l.IsStockLine && baseOf[l.Id] != 0).ToList();
        if (services.Count > 0)
        {
            var servicesAccount = await SystemAccounts.RefAsync(_db, DefaultAccounts.PurchasedServices, ct);
            foreach (var l in services) Add(servicesAccount, l.CostCenterId, sign * baseOf[l.Id]);
        }
        if (baseVat != 0) Add(accounts.InputVatRef(), null, sign * baseVat);
        Add(await CounterAccountAsync(c, ct), null, -sign * (baseNet + baseVat));

        var lines = amounts.Where(a => a.Value != 0)
            .Select(a => a.Value > 0 ? new PostingLine(a.Key.Account, a.Value, 0, null, a.Key.Center) : new PostingLine(a.Key.Account, 0, -a.Value, null, a.Key.Center))
            .ToList();
        return new PricedLines(lines, inventory, expensed, expensedAccount);
    }

    /// <summary>
    /// قيد نقل المراكز (sign = 1) أو إلغائه: لكل سطر مدين الحساب نفسه بالمركز الجديد ودائنه بالقديم بصافي السطر بعد المرتجعات. الحساب كما رُحّل
    /// عليه السطر: مخزون موقعه (أو المشتريات في الجرد الدوري) للصنف، والمشتريات الخدمية للبند.
    /// </summary>
    private async Task<List<PostingLine>> ReclassLinesAsync(PurchaseInvoiceCorrection c, AccountingSettings accounts, DateTime date, int sign, CancellationToken ct)
    {
        var invoice = await _db.Set<PurchaseInvoice>().AsNoTracking().Where(i => i.Id == c.OriginalInvoiceId)
            .Select(i => new { i.IssueDate, i.InventoryAccountCode, i.InventoryAccountId }).FirstAsync(ct);
        var periodic = accounts.IsPeriodic(invoice.IssueDate);
        var servicesAccount = await SystemAccounts.RefAsync(_db, DefaultAccounts.PurchasedServices, ct);
        var lines = new List<PostingLine>();
        foreach (var l in c.Lines.Where(l => l.ReclassAmount != 0))
        {
            var account = !l.IsStockLine ? servicesAccount
                : periodic ? accounts.PurchasesRef()
                : AccountRef.Of(invoice.InventoryAccountCode, invoice.InventoryAccountId) ?? await accounts.InventoryRefAsync(_db, l.WarehouseId, ct);
            var amount = l.ReclassAmount;
            var (debitCenter, creditCenter) = sign > 0 ? (l.ToCostCenterId, l.FromCostCenterId) : (l.FromCostCenterId, l.ToCostCenterId);
            if (amount < 0) { amount = -amount; (debitCenter, creditCenter) = (creditCenter, debitCenter); }
            lines.Add(new PostingLine(account, amount, 0, l.ItemName, debitCenter));
            lines.Add(new PostingLine(account, 0, amount, l.ItemName, creditCenter));
        }
        return lines;
    }

    /// <summary>طلب الفاتورة التكميلية: المورد والعملة وسعر الصرف وطريقة التسعير والضريبة من الأصل، وأسطرها من أسطر التصحيح بتاريخه.</summary>
    private async Task<CreateInvoiceDto> SupplementaryRequestAsync(PurchaseInvoiceCorrection c, CancellationToken ct)
    {
        var invoice = await LoadInvoiceAsync(c.OriginalInvoiceId, ct);
        await PurchaseCorrections.ApplyPostedAsync(_db, invoice, ct);
        var lineOf = invoice.Items.ToDictionary(l => l.Id);
        var hasSupplier = await SupplierAccountAsync(invoice, ct) != null;
        return new CreateInvoiceDto
        {
            Kind = InvoiceKind.Purchase, InvoiceType = invoice.InvoiceType, Status = "posted",
            IssueDate = c.Date, IssueTime = SaudiTime.Now.ToString("HH:mm:ss"),
            PartyName = invoice.PartyName, PartyId = invoice.PartyId, PartyVatNumber = invoice.PartyVatNumber, PartyCrNumber = invoice.PartyCrNumber,
            PartyPhone = invoice.PartyPhone, PartyEmail = invoice.PartyEmail, PartyAddress = invoice.PartyAddress,
            PartyIdType = invoice.PartyIdType, PartyIdNumber = invoice.PartyIdNumber, PartyStreet = invoice.PartyStreet, PartyBuildingNo = invoice.PartyBuildingNo,
            PartyDistrict = invoice.PartyDistrict, PartyCity = invoice.PartyCity, PartyPostalCode = invoice.PartyPostalCode,
            PartyAdditionalNo = invoice.PartyAdditionalNo, PartyCountry = invoice.PartyCountry,
            WarehouseId = invoice.WarehouseId, CostCenterId = invoice.CostCenterId,
            // المورد بحساب: آجل عليه؛ وإلا بطريقة دفع الأصل (نقدية)
            PaymentMethod = hasSupplier ? PaymentMethod.Credit : invoice.PaymentMethod,
            PaymentMethodCode = hasSupplier ? null : invoice.PaymentMethodCode,
            CurrencyCode = invoice.CurrencyCode, ExchangeRate = Fx(invoice), VatTreatment = invoice.VatTreatment,
            VatTreatmentReasonCode = invoice.VatTreatmentReasonCode, PricingMethod = invoice.PricingMethod,
            ReferenceNumber = c.SupplierNoteNumber,
            Notes = $"فاتورة تكميلية لفاتورة المشتريات {invoice.InvoiceNumber} (تصحيح {c.CorrectionNumber}): {c.Reason}",
            Items = c.Lines.OrderBy(l => l.LineNo).Select(l =>
            {
                var src = lineOf[l.OriginalLineId!.Value];
                return new InvoiceItemDto
                {
                    ItemId = src.ItemId, ItemName = src.ItemName, Sku = src.Sku, Unit = src.Unit, UnitFactor = InvoiceLineStock.Factor(src),
                    Quantity = l.Quantity, UnitPrice = l.UnitPrice, Discount = l.Discount, VatRate = src.VatRate, VatCategory = src.VatCategory,
                    VatExemptionReasonCode = src.VatExemptionReasonCode, CostCenterId = src.CostCenterId, WarehouseId = src.WarehouseId,
                    ExciseTaxRate = src.ExciseTaxRate, ExciseRetailPrice = src.ExciseRetailPrice, ExciseStandardPrice = src.ExciseStandardPrice,
                };
            }).ToList(),
        };
    }

    // ---------- البناء ----------

    /// <summary>
    /// يبني مستند التصحيح من طلبه على حال الفاتورة الآن: أسعارها السارية (بعد التصحيحات المرحّلة) وكمياتها الصافية بعد المرتجعات.
    /// الأرقام كلها من الخادم: يُسعَّر المستند كله قبل التصحيح وبعده بمحرك التسعير نفسه، فيدخل توزيع خصم الفاتورة على الأسطر.
    /// </summary>
    private async Task<PurchaseInvoiceCorrection> BuildAsync(SavePurchaseInvoiceCorrectionDto d, CancellationToken ct)
    {
        if (!Enum.IsDefined(d.Type)) throw new ValidationFailedException(Messages.PurchaseCorrectionTypeInvalid);
        if (string.IsNullOrWhiteSpace(d.Reason)) throw new ValidationFailedException(Messages.PurchaseCorrectionReasonRequired);
        var invoice = await LoadInvoiceAsync(d.OriginalInvoiceId, ct);
        if (IneligibleReason(invoice) is { } reason) throw new ConflictException(reason);
        var date = (d.Date ?? SaudiTime.Today).Date;
        if (date < invoice.IssueDate.Date) throw new ValidationFailedException(string.Format(Messages.PurchaseCorrectionDateBeforeInvoice, invoice.IssueDate));
        await _periods.EnsureOpenAsync(date, ct);

        await PurchaseCorrections.ApplyPostedAsync(_db, invoice, ct);
        var lines = invoice.Items.ToList();
        var index = lines.Select((l, i) => (l.Id, i)).ToDictionary(x => x.Id, x => x.i);
        if (d.Lines.Count == 0 && d.Type != PurchaseCorrectionType.PriceAdjustment) throw new ValidationFailedException(Messages.PurchaseCorrectionNoChange);
        if (d.Lines.Any(l => !index.ContainsKey(l.OriginalLineId)) || d.Lines.Select(l => l.OriginalLineId).Distinct().Count() != d.Lines.Count)
            throw new ValidationFailedException(string.Format(Messages.PurchaseCorrectionLineInvalid, invoice.InvoiceNumber));

        var fx = Fx(invoice);
        var c = new PurchaseInvoiceCorrection
        {
            Date = date, Type = d.Type, OriginalInvoiceId = invoice.Id, OriginalInvoiceNumber = invoice.InvoiceNumber,
            SupplierId = invoice.SupplierId ?? invoice.PartyId, SupplierName = invoice.PartyName, Reason = d.Reason.Trim(),
            Notes = string.IsNullOrWhiteSpace(d.Notes) ? null : d.Notes.Trim(),
            SupplierNoteNumber = string.IsNullOrWhiteSpace(d.SupplierNoteNumber) ? null : d.SupplierNoteNumber.Trim(),
            SupplierNoteDate = d.SupplierNoteDate?.Date,
            CurrencyCode = invoice.CurrencyCode, ExchangeRate = fx,
            OriginalInvoiceDiscount = invoice.InvoiceDiscount, CorrectedInvoiceDiscount = invoice.InvoiceDiscount,
        };
        if (c.SupplierId.HasValue && !await _db.Set<Supplier>().AnyAsync(s => s.Id == c.SupplierId, ct)) c.SupplierId = null;

        var returned = await PurchaseCorrections.ReturnedPerLineAsync(_db, invoice, ct);
        var before = Price(invoice, lines, invoice.InvoiceDiscount);
        var lineNo = 0;
        PurchaseInvoiceCorrectionLine NewLine(InvoiceItemBase src) => new()
        {
            LineNo = ++lineNo, OriginalLineId = src.Id, ItemId = src.ItemId, ItemName = src.ItemName, Unit = src.Unit, UnitFactor = InvoiceLineStock.Factor(src),
            WarehouseId = TradeInvoiceEngine.SiteOf(invoice, src), IsStockLine = InvoiceLineStock.MovesItself(src), CostCenterId = src.CostCenterId,
            OriginalQuantity = src.Quantity, ReturnedQuantity = returned.GetValueOrDefault(src.Id),
            NetQuantity = src.Quantity - returned.GetValueOrDefault(src.Id), VatRate = src.VatRate,
            OriginalUnitPrice = src.UnitPrice, CorrectedUnitPrice = src.UnitPrice, OriginalDiscount = src.Discount, CorrectedDiscount = src.Discount,
            OriginalVatAmount = before.Lines[index[src.Id]].VatAmount, CorrectedVatAmount = before.Lines[index[src.Id]].VatAmount,
        };

        switch (d.Type)
        {
            case PurchaseCorrectionType.PriceAdjustment:
            {
                // ضريبة المدخلات لا تُعدَّل إلا بمستند ضريبي من المورد
                c.AdjustVat = d.AdjustVat;
                if (c.AdjustVat) RequireSupplierNote(c);
                var given = d.Lines.ToDictionary(l => l.OriginalLineId);
                var corrected = lines.Select(l => given.TryGetValue(l.Id, out var g)
                    ? (Price: g.CorrectedUnitPrice ?? l.UnitPrice, Discount: g.CorrectedDiscount ?? l.Discount)
                    : (Price: l.UnitPrice, Discount: l.Discount)).ToList();
                c.CorrectedInvoiceDiscount = d.CorrectedInvoiceDiscount ?? invoice.InvoiceDiscount;
                if (corrected.Any(x => x.Price < 0 || x.Discount < 0) || c.CorrectedInvoiceDiscount < 0)
                    throw new ValidationFailedException(Messages.PurchaseCorrectionValuesInvalid);
                var after = DocumentPricing.Price(lines.Select((l, i) => new PricedLineInput(l.Quantity, corrected[i].Price, corrected[i].Discount, l.VatRate,
                    // السطر المصحَّح بإشعار ضريبي تُحسب ضريبته من جديد؛ وغيره يبقى بضريبته المُدخلة كما صدر
                    c.AdjustVat && given.ContainsKey(l.Id) ? null : l.VatAmountOverride,
                    l.ExciseTaxRate, l.ExciseRetailPrice, l.ExciseStandardPrice)).ToList(), c.CorrectedInvoiceDiscount, invoice.PricingMethod);
                for (var i = 0; i < lines.Count; i++)
                {
                    var src = lines[i];
                    var netChange = after.Lines[i].Net - before.Lines[i].Net;
                    var vatChange = c.AdjustVat ? after.Lines[i].VatAmount - before.Lines[i].VatAmount : 0;
                    if (netChange == 0 && vatChange == 0) continue;
                    if (IsLocked(src)) throw new ConflictException(string.Format(Messages.PurchaseCorrectionLineLocked, src.ItemName));
                    var line = NewLine(src);
                    if (line.NetQuantity <= 0) throw new ConflictException(string.Format(Messages.PurchaseCorrectionNoNetQuantity, src.ItemName));
                    // الفرق على الكمية الصافية: ما أُرجع للمورد رُدّ بسعره حينها، فلا يُصحَّح مرتين
                    var ratio = line.NetQuantity / src.Quantity;
                    (line.CorrectedUnitPrice, line.CorrectedDiscount) = corrected[i];
                    line.CorrectedVatAmount = c.AdjustVat ? after.Lines[i].VatAmount : line.OriginalVatAmount;
                    line.NetDifference = DocumentPricing.Round(netChange * ratio);
                    line.VatDifference = DocumentPricing.Round(vatChange * ratio);
                    if (line.IsStockLine)
                        line.BaseUnitCostDelta = Math.Round(DocumentPricing.Round(line.NetDifference * fx) / (line.NetQuantity * line.UnitFactor), 4);
                    if (line.NetDifference == 0 && line.VatDifference == 0) continue;
                    c.Lines.Add(line);
                }
                break;
            }
            case PurchaseCorrectionType.CostCenterReclass:
            {
                foreach (var g in d.Lines)
                {
                    var src = lines[index[g.OriginalLineId]];
                    if (g.ToCostCenterId == src.CostCenterId) continue;
                    if (src.ProjectResourceId.HasValue) throw new ConflictException(string.Format(Messages.PurchaseCorrectionLineLocked, src.ItemName));
                    var line = NewLine(src);
                    if (line.NetQuantity <= 0) throw new ConflictException(string.Format(Messages.PurchaseCorrectionNoNetQuantity, src.ItemName));
                    (line.FromCostCenterId, line.ToCostCenterId) = (src.CostCenterId, g.ToCostCenterId);
                    line.ReclassAmount = DocumentPricing.Round(before.Lines[index[src.Id]].Net * line.NetQuantity / src.Quantity * fx);
                    c.Lines.Add(line);
                }
                if (c.Lines.Count > 0)
                {
                    await LineDimensions.EnsureAsync(_db, c.Lines.Select(l => (l.WarehouseId, l.ToCostCenterId)), ct);
                    await CostCenterRules.EnsureCanAssignAsync(_permissions, true, ct);
                }
                break;
            }
            case PurchaseCorrectionType.SupplementaryQuantity:
            {
                var inputs = new List<PricedLineInput>();
                foreach (var g in d.Lines.Where(l => l.Quantity != 0))
                {
                    var src = lines[index[g.OriginalLineId]];
                    if (g.Quantity < 0) throw new ValidationFailedException(Messages.PurchaseCorrectionValuesInvalid);
                    if (IsLocked(src)) throw new ConflictException(string.Format(Messages.PurchaseCorrectionLineLocked, src.ItemName));
                    var line = NewLine(src);
                    (line.Quantity, line.UnitPrice, line.Discount) = (g.Quantity, g.UnitPrice ?? src.UnitPrice, g.Discount);
                    c.Lines.Add(line);
                    inputs.Add(new PricedLineInput(line.Quantity, line.UnitPrice, line.Discount, src.VatRate, null, src.ExciseTaxRate, src.ExciseRetailPrice, src.ExciseStandardPrice));
                }
                if (inputs.Count > 0)
                {
                    var priced = DocumentPricing.Price(inputs, 0, invoice.PricingMethod);
                    var added = c.Lines.ToList();
                    for (var i = 0; i < added.Count; i++) (added[i].NetDifference, added[i].VatDifference) = (priced.Lines[i].Net, priced.Lines[i].VatAmount);
                    // فاتورة ضريبية جديدة من المورد: رقمها وتاريخها يُثبتان ضريبتها
                    c.AdjustVat = true;
                    if (priced.VatTotal != 0) RequireSupplierNote(c);
                }
                break;
            }
        }
        if (c.Lines.Count == 0) throw new ValidationFailedException(Messages.PurchaseCorrectionNoChange);

        c.NetDifference = c.Lines.Sum(l => l.NetDifference);
        c.VatDifference = c.Lines.Sum(l => l.VatDifference);
        c.TotalDifference = c.NetDifference + c.VatDifference;
        c.BaseNetDifference = c.Lines.Sum(l => DocumentPricing.Round(l.NetDifference * fx));
        c.BaseVatDifference = c.Lines.Sum(l => DocumentPricing.Round(l.VatDifference * fx));

        // الفرق المالي يُسوّى على المورد؛ فاتورة بلا حساب مورد (نقدية) على حساب خزينة/بنك يختاره المستخدم
        if (c.Type == PurchaseCorrectionType.PriceAdjustment && await SupplierAccountAsync(invoice, ct) == null)
        {
            var code = d.SettlementAccountCode?.Trim();
            if (string.IsNullOrEmpty(code) && d.SettlementAccountId.HasValue)
                code = await _db.Set<Account>().AsNoTracking().Where(a => a.Id == d.SettlementAccountId).Select(a => a.Code).FirstOrDefaultAsync(ct);
            if (string.IsNullOrEmpty(code)) throw new ValidationFailedException(Messages.PurchaseCorrectionSettlementRequired);
            var account = await _db.Set<Account>().AsNoTracking().Where(a => a.Code == code && a.IsActive).Select(a => new { a.Code, a.Id }).FirstOrDefaultAsync(ct);
            if (account == null || !(await TreasuryAccounts.LoadAsync(_db, ct)).IsPostingCash(account.Code))
                throw new ValidationFailedException(Messages.PurchaseCorrectionSettlementInvalid);
            (c.SettlementAccountCode, c.SettlementAccountId) = (account.Code, account.Id);
        }
        return c;
    }

    private static void RequireSupplierNote(PurchaseInvoiceCorrection c)
    {
        if (c.SupplierNoteNumber == null || c.SupplierNoteDate == null) throw new ValidationFailedException(Messages.PurchaseCorrectionSupplierNoteRequired);
    }

    /// <summary>تسعير أسطر الفاتورة بقيمها الحالية (بعد التصحيحات المرحّلة) بمحرك التسعير نفسه.</summary>
    private static PricedDocument Price(InvoiceBase invoice, IReadOnlyList<InvoiceItemBase> lines, decimal invoiceDiscount)
        => DocumentPricing.Price(lines.Select(l => new PricedLineInput(l.Quantity, l.UnitPrice, l.Discount, l.VatRate, l.VatAmountOverride,
            l.ExciseTaxRate, l.ExciseRetailPrice, l.ExciseStandardPrice)).ToList(), invoiceDiscount, invoice.PricingMethod);

    // ---------- القواعد ----------

    /// <summary>
    /// سبب رفض التصحيح، أو null: فاتورة مشتريات مرحّلة (لا مرتجع)، وليست «غير مستلمة» (قيمتها على حساب البضاعة غير المستلمة: تُعالج مستقلة).
    /// </summary>
    private static string? IneligibleReason(PurchaseInvoice invoice)
    {
        if (invoice.Kind != InvoiceKind.Purchase || invoice.IsReturn || invoice.OriginalInvoiceId.HasValue || invoice.Status != "posted")
            return string.Format(Messages.PurchaseCorrectionInvoiceInvalid, invoice.InvoiceNumber);
        if (invoice.DeliveryDeferred) return Messages.PurchaseCorrectionDeliveryDeferred;
        return null;
    }

    /// <summary>سطر لا يُصحَّح سعره بهذا المستند: مجمّع/مركّب (تكلفة مكوناته على حركاتها)، أو معدة مستأجرة (يتبعها استحقاق الإيجار).</summary>
    private static bool IsLocked(InvoiceItemBase line) => InvoiceLineStock.SellsComponents(line) || line.ProjectResourceId.HasValue;

    /// <summary>
    /// لا يُلغى تصحيح بُني عليه ما بعده: تصحيح أحدث مرحّل على الأسطر نفسها (السعر الساري منه)، أو مرتجع مرحّل بعده (رُدّ بالسعر المصحَّح).
    /// </summary>
    private async Task EnsureCancellableAsync(PurchaseInvoiceCorrection c, CancellationToken ct)
    {
        var lineIds = c.Lines.Select(l => l.OriginalLineId).OfType<Guid>().ToList();
        var later = await _db.Set<PurchaseInvoiceCorrection>().AsNoTracking()
            .Where(x => x.Id != c.Id && x.OriginalInvoiceId == c.OriginalInvoiceId && x.Status == PurchaseCorrectionStatus.Posted && x.Type == c.Type
                && x.PostedAt > c.PostedAt && x.Lines.Any(l => l.OriginalLineId != null && lineIds.Contains(l.OriginalLineId.Value)))
            .Select(x => x.CorrectionNumber).FirstOrDefaultAsync(ct);
        if (later != null) throw new ConflictException(string.Format(Messages.PurchaseCorrectionHasLaterCorrection, later));
        var postedAt = c.PostedAt ?? c.CreatedAt;
        var laterReturn = await _db.Set<PurchaseReturn>().AsNoTracking()
            .Where(r => r.OriginalInvoiceId == c.OriginalInvoiceId && r.Status == "posted" && r.CreatedAt > postedAt)
            .Select(r => r.InvoiceNumber).FirstOrDefaultAsync(ct);
        if (laterReturn != null) throw new ConflictException(string.Format(Messages.PurchaseCorrectionHasLaterReturn, laterReturn));
    }

    private async Task EnsureNoOtherDraftAsync(Guid invoiceId, Guid? exceptId, CancellationToken ct)
    {
        var draft = await _db.Set<PurchaseInvoiceCorrection>().AsNoTracking()
            .Where(c => c.OriginalInvoiceId == invoiceId && c.Status == PurchaseCorrectionStatus.Draft && c.Id != exceptId)
            .Select(c => new { c.CorrectionNumber, c.OriginalInvoiceNumber }).FirstOrDefaultAsync(ct);
        if (draft != null) throw new ConflictException(string.Format(Messages.PurchaseCorrectionOpenDraftExists, draft.OriginalInvoiceNumber, draft.CorrectionNumber));
    }

    /// <summary>حساب المورد كما في قيد الفاتورة (PartyAccount)، أو null لفاتورة بلا مورد بحساب.</summary>
    private async Task<AccountRef?> SupplierAccountAsync(InvoiceBase invoice, CancellationToken ct)
    {
        if (!invoice.PartyId.HasValue) return null;
        var party = await _db.Set<Supplier>().AsNoTracking().Where(s => s.Id == invoice.PartyId)
            .Select(s => new { Code = (string?)s.AccountCode, Id = s.AccountId }).FirstOrDefaultAsync(ct);
        return party == null ? null : AccountRef.Of(party.Code, party.Id);
    }

    /// <summary>الطرف المقابل للفرق: حساب المورد، وإلا حساب التسوية المختار.</summary>
    private async Task<AccountRef> CounterAccountAsync(PurchaseInvoiceCorrection c, CancellationToken ct)
    {
        if (AccountRef.Of(c.SettlementAccountCode, c.SettlementAccountId) is { } settlement) return settlement;
        var invoice = await _db.Set<PurchaseInvoice>().AsNoTracking().FirstAsync(i => i.Id == c.OriginalInvoiceId, ct);
        return await SupplierAccountAsync(invoice, ct) ?? throw new ValidationFailedException(Messages.PurchaseCorrectionSettlementRequired);
    }

    private async Task<PurchaseInvoice> LoadInvoiceAsync(Guid id, CancellationToken ct)
        // غير متتبَّعة دائماً: تُطبَّق عليها التصحيحات المرحّلة في الذاكرة دون أن تُحفظ
        => await _db.Set<PurchaseInvoice>().AsNoTracking().Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id, ct)
           ?? throw new NotFoundException(Messages.InvoiceNotFound);

    private static decimal Fx(InvoiceBase invoice) => invoice.ExchangeRate <= 0 ? 1 : invoice.ExchangeRate;

    private static string DescribeType(PurchaseCorrectionType type) => type switch
    {
        PurchaseCorrectionType.PriceAdjustment => "تصحيح سعر",
        PurchaseCorrectionType.CostCenterReclass => "نقل مراكز تكلفة",
        _ => "زيادة كمية",
    };

    /// <summary>القيم قبل التصحيح وبعده لكل سطر (لسجل التدقيق).</summary>
    private static string Snapshot(PurchaseInvoiceCorrection c) => System.Text.Json.JsonSerializer.Serialize(c.Lines.OrderBy(l => l.LineNo).Select(l => new
    {
        l.ItemName, l.OriginalQuantity, l.ReturnedQuantity, l.NetQuantity, l.OriginalUnitPrice, l.CorrectedUnitPrice, l.OriginalDiscount, l.CorrectedDiscount,
        l.OriginalVatAmount, l.CorrectedVatAmount, l.FromCostCenterId, l.ToCostCenterId, l.Quantity, l.UnitPrice,
    }));

    private static SavePurchaseInvoiceCorrectionDto ToSaveDto(PurchaseInvoiceCorrection c) => new()
    {
        OriginalInvoiceId = c.OriginalInvoiceId, Type = c.Type, Date = c.Date, Reason = c.Reason, AdjustVat = c.AdjustVat,
        SupplierNoteNumber = c.SupplierNoteNumber, SupplierNoteDate = c.SupplierNoteDate, Notes = c.Notes,
        CorrectedInvoiceDiscount = c.Type == PurchaseCorrectionType.PriceAdjustment ? c.CorrectedInvoiceDiscount : null,
        SettlementAccountCode = c.SettlementAccountCode, SettlementAccountId = c.SettlementAccountId,
        Lines = c.Lines.Where(l => l.OriginalLineId.HasValue).OrderBy(l => l.LineNo).Select(l => new SavePurchaseInvoiceCorrectionLineDto
        {
            OriginalLineId = l.OriginalLineId!.Value,
            CorrectedUnitPrice = c.Type == PurchaseCorrectionType.PriceAdjustment ? l.CorrectedUnitPrice : null,
            CorrectedDiscount = c.Type == PurchaseCorrectionType.PriceAdjustment ? l.CorrectedDiscount : null,
            ToCostCenterId = l.ToCostCenterId, Quantity = l.Quantity,
            UnitPrice = c.Type == PurchaseCorrectionType.SupplementaryQuantity ? l.UnitPrice : null, Discount = l.Discount,
        }).ToList(),
    };

    private void Replace(PurchaseInvoiceCorrection target, PurchaseInvoiceCorrection fresh)
    {
        _db.RemoveRange(target.Lines);
        target.Lines.Clear();
        target.Date = fresh.Date; target.Type = fresh.Type; target.SupplierId = fresh.SupplierId; target.SupplierName = fresh.SupplierName;
        target.Reason = fresh.Reason; target.Notes = fresh.Notes; target.AdjustVat = fresh.AdjustVat;
        target.SupplierNoteNumber = fresh.SupplierNoteNumber; target.SupplierNoteDate = fresh.SupplierNoteDate;
        target.CurrencyCode = fresh.CurrencyCode; target.ExchangeRate = fresh.ExchangeRate;
        target.OriginalInvoiceDiscount = fresh.OriginalInvoiceDiscount; target.CorrectedInvoiceDiscount = fresh.CorrectedInvoiceDiscount;
        target.NetDifference = fresh.NetDifference; target.VatDifference = fresh.VatDifference; target.TotalDifference = fresh.TotalDifference;
        target.BaseNetDifference = fresh.BaseNetDifference; target.BaseVatDifference = fresh.BaseVatDifference;
        target.SettlementAccountCode = fresh.SettlementAccountCode; target.SettlementAccountId = fresh.SettlementAccountId;
        foreach (var line in fresh.Lines) { target.Lines.Add(line); _db.Add(line); }
    }

    private static PurchaseInvoiceCorrectionDto ToDto(PurchaseInvoiceCorrection c)
    {
        var dto = Mapper.Map<PurchaseInvoiceCorrectionDto>(c);
        dto.Lines = c.Lines.OrderBy(l => l.LineNo).Select(Mapper.Map<PurchaseInvoiceCorrectionLineDto>).ToList();
        return dto;
    }
}
