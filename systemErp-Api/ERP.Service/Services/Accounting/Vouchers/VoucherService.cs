using ERP.Core.Contracts.Shared;
using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using ERP.Service.Services.Shared.Text;

namespace ERP.Service.Services.Accounting;

public class VoucherService : IVoucherService
{
    private readonly ErpDbContext _db;
    private readonly IAccountingPostingService _posting;
    private readonly INumberSequenceService _numbers;
    private readonly ITransactionRunner _tx;
    private readonly IAuditService _audit;

    public VoucherService(ErpDbContext db, IAccountingPostingService posting, INumberSequenceService numbers, ITransactionRunner tx, IAuditService audit)
    {
        _audit = audit;
        _db = db; _posting = posting; _numbers = numbers; _tx = tx;
    }

    public async Task<PagedResult<VoucherDto>> ListAsync(PaginationParams p, CancellationToken ct = default)
    {
        var q = _db.Set<Voucher>().AsNoTracking().AsQueryable();
        if (p.StartDate.HasValue) q = q.Where(v => v.Date >= p.StartDate);
        if (p.EndDate.HasValue) q = q.Where(v => v.Date <= p.EndDate);
        if (!string.IsNullOrWhiteSpace(p.Status) && Enum.TryParse<VoucherType>(p.Status, true, out var type)) q = q.Where(v => v.Type == type);
        if (!string.IsNullOrWhiteSpace(p.SearchTerm))
        {
            var t = p.SearchTerm.Trim();
            q = q.Where(v => v.VoucherNumber.Contains(t) || v.PartyName.Contains(t) || (v.ReferenceNumber != null && v.ReferenceNumber.Contains(t)));
        }
        var total = await q.CountAsync(ct);
        var items = await q.Include(v => v.PaymentSplits).Include(v => v.Allocations).Include(v => v.Lines).OrderByDescending(v => v.Date).ThenByDescending(v => v.VoucherNumber)
            .Skip((p.NormalizedPage - 1) * p.NormalizedSize).Take(p.NormalizedSize).ToListAsync(ct);
        return new PagedResult<VoucherDto>
        {
            Items = await WithSiteNamesAsync(items, ct),
            TotalCount = total, PageNumber = p.NormalizedPage, PageSize = p.NormalizedSize,
        };
    }

    public async Task<VoucherDto> GetAsync(Guid id, CancellationToken ct = default)
        => (await WithSiteNamesAsync(new List<Voucher>
        {
            await _db.Set<Voucher>().AsNoTracking().Include(v => v.PaymentSplits).Include(v => v.Allocations).Include(v => v.Lines).FirstOrDefaultAsync(v => v.Id == id, ct)
                ?? throw new NotFoundException(Messages.VoucherNotFound),
        }, ct))[0];

    /// <summary>
    /// اسم الموقع للطباعة (عرض فقط، لا أثر على القيد ولا الخزينة): موقع السند إن وُجد، وإلا موقع أول فاتورة وُزِّع عليها
    /// (سند قبض أمر التفصيل يتبع موقع فواتير الأمر).
    /// </summary>
    private async Task<List<VoucherDto>> WithSiteNamesAsync(List<Voucher> vouchers, CancellationToken ct)
    {
        var dtos = vouchers.Select(Mapper.Map<VoucherDto>).ToList();
        foreach (var d in dtos.Where(d => d.Lines.Count > 1)) d.Lines = d.Lines.OrderBy(l => l.LineNo).ToList();
        var invoiceIds = vouchers.Where(v => v.WarehouseId == null).SelectMany(v => v.Allocations.Select(a => a.InvoiceId)).Distinct().ToList();
        var invoiceSites = invoiceIds.Count == 0 ? new Dictionary<Guid, Guid>()
            : await _db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id) && i.WarehouseId != null)
                .ToDictionaryAsync(i => i.Id, i => i.WarehouseId!.Value, ct);
        var sites = vouchers.Select(v => v.WarehouseId ?? v.Allocations.Select(a => invoiceSites.TryGetValue(a.InvoiceId, out var s) ? s : (Guid?)null)
            .FirstOrDefault(s => s != null)).ToList();
        var siteIds = sites.OfType<Guid>().Distinct().ToList();
        if (siteIds.Count == 0) return dtos;
        var names = await _db.Set<Warehouse>().AsNoTracking().Where(w => siteIds.Contains(w.Id)).ToDictionaryAsync(w => w.Id, w => w.NameAr, ct);
        for (var i = 0; i < dtos.Count; i++)
            if (sites[i] is Guid site) dtos[i].SiteName = names.GetValueOrDefault(site);
        return dtos;
    }

    public Task<VoucherDto> CreateAsync(CreateVoucherDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            // إعادة إرسال الطلب نفسه تُرجع السند الأول ولا تُنشئ ثانياً
            var claim = await IdempotencyClaims.ClaimAsync(_db, IdempotencyClaims.Voucher, r.ClientRequestId, token);
            if (claim.ExistingDocumentId is { } replayed) return await GetAsync(replayed, token);
            await PrepareDepositAsync(r, null, token);
            // السند الجديد الذي يدخله المستخدم: طريقة الدفع يختارها بنفسه (سندات النظام تحدد حسابها)
            if (!r.SystemGenerated && !r.IsSplitPayment && r.PaymentMethod != "deposit")
                await PaymentMethodRules.EnsureCodeChosenAsync(_db, r.PaymentMethodCode, token);
            await ApplyPaymentMethodsAsync(r, token);
            await PrepareCompoundAsync(r, null, token);
            Validate(r);
            if (!r.IsCompound) await PrepareAllocationsAsync(r, null, token);
            var voucher = Mapper.Map<Voucher>(r);
            voucher.Module = await ResolveModuleAsync(r, token);
            if (r.DepositVehicleId.HasValue) voucher.DepositStatus = "open";
            voucher.Date = r.Date == default ? SaudiTime.Today : r.Date;
            // يدوي إن ضُبط نوع السند يدوياً (من شاشة المستخدم)، وإلا تلقائي بإعداد النوع وسنة تاريخ السند
            voucher.VoucherNumber = await _numbers.AssignAsync(new DocumentNumberRequest
            {
                Key = r.Type == VoucherType.Receipt ? "receipt_voucher" : "payment_voucher", DefaultPrefix = r.Type == VoucherType.Receipt ? "RV-" : "PV-",
                WarehouseId = voucher.WarehouseId, Date = voucher.Date, ManualNumber = r.VoucherNumber, UserEntered = !r.SystemGenerated,
                Exists = (n, c) => _db.Set<Voucher>().AnyAsync(v => v.VoucherNumber == n, c),
            }, token);
            voucher.AmountInWordsAr = ArabicAmountInWords.Riyals(r.Amount);
            _db.Add(voucher);
            claim.Complete(voucher.Id);
            await _db.SaveChangesAsync(token);
            await PostAsync(voucher, r, token);
            if (r.DepositVehicleId.HasValue)
                await ERP.Service.Services.CarShowroom.VehicleReservations.HoldAsync(_db, r.DepositVehicleId.Value, voucher.DepositCustomerId, voucher.PartyName, null, voucher.Id, token);
            await _audit.LogAsync("VOUCHER_CREATED", nameof(Voucher), voucher.Id.ToString(), $"سند {voucher.VoucherNumber} بمبلغ {voucher.Amount:0.00} - {voucher.PartyName}", token);
            return await GetAsync(voucher.Id, token);
        }, ct);

    /// <summary>تعديل سند: يُعكس قيده القديم ويُرحَّل قيد جديد بنفس رقم السند (النوع لا يتغيّر).</summary>
    public Task<VoucherDto> UpdateAsync(Guid id, UpdateVoucherDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var voucher = await _db.Set<Voucher>().Include(v => v.PaymentSplits).Include(v => v.Allocations).Include(v => v.Lines).FirstOrDefaultAsync(v => v.Id == id, token)
                ?? throw new NotFoundException(Messages.VoucherNotFound);
            if (r.Type != voucher.Type) throw new ConflictException(Messages.CannotChangeVoucherType);
            if (r.IsCompound != voucher.IsCompound) throw new ConflictException(Messages.VoucherCompoundTypeLocked);
            await PrepareDepositAsync(r, voucher, token);
            await ApplyPaymentMethodsAsync(r, token);
            await PrepareCompoundAsync(r, voucher.Id, token);
            Validate(r);
            if (!r.IsCompound) await PrepareAllocationsAsync(r, voucher.Id, token);

            if (voucher.JournalEntryId.HasValue)
                await _posting.ReverseAsync(voucher.JournalEntryId.Value, $"تعديل السند {voucher.VoucherNumber}", token);

            var number = voucher.VoucherNumber;
            var date = voucher.Date;
            Mapper.Apply(r, voucher);
            voucher.Module = await ResolveModuleAsync(r, token, voucher.Module);
            voucher.VoucherNumber = number;
            voucher.Date = r.Date == default ? date : r.Date;
            voucher.AmountInWordsAr = ArabicAmountInWords.Riyals(r.Amount);
            _db.RemoveRange(voucher.PaymentSplits);
            voucher.PaymentSplits.Clear();
            foreach (var s in r.PaymentSplits)
                voucher.PaymentSplits.Add(new VoucherPaymentSplit { Method = s.Method, PaymentMethodCode = s.PaymentMethodCode, Amount = s.Amount, Reference = s.Reference });
            _db.RemoveRange(voucher.Allocations);
            voucher.Allocations.Clear();
            foreach (var a in r.Allocations)
                voucher.Allocations.Add(new VoucherAllocation { InvoiceId = a.InvoiceId, InvoiceNumber = a.InvoiceNumber ?? string.Empty, Amount = a.Amount });
            _db.RemoveRange(voucher.Lines);
            voucher.Lines.Clear();
            foreach (var l in r.Lines)
                voucher.Lines.Add(new VoucherLine
                {
                    LineNo = l.LineNo, AccountCode = l.AccountCode, AccountId = l.AccountId, AccountName = l.AccountName ?? string.Empty, Description = l.Description,
                    Amount = l.Amount, VatAmount = l.VatAmount, CostCenterId = l.CostCenterId, InvoiceId = l.InvoiceId, InvoiceNumber = l.InvoiceNumber,
                });
            await _db.SaveChangesAsync(token);

            await PostAsync(voucher, r, token);
            await _audit.LogAsync("VOUCHER_UPDATED", nameof(Voucher), id.ToString(), $"تعديل السند {voucher.VoucherNumber}: المبلغ {voucher.Amount:0.00}", token);
            return await GetAsync(id, token);
        }, ct);

    /// <summary>
    /// سند العربون: قبض فقط على مركبة قابلة للبيع، حسابه المقابل عربونات العملاء (216) بلا ضريبة ولا توزيع على فواتير،
    /// ولا يُعدَّل بعد خصمه من فاتورة بيع. لا يُحوَّل سند عادي إلى عربون ولا العكس.
    /// </summary>
    private async Task PrepareDepositAsync(CreateVoucherDto r, Voucher? existing, CancellationToken ct)
    {
        if (existing != null && existing.DepositVehicleId != r.DepositVehicleId)
            throw new ConflictException("لا يُحوَّل سند عادي إلى سند عربون ولا العكس، ولا تُغيَّر مركبته.");
        if (!r.DepositVehicleId.HasValue) return;
        if (r.Type != VoucherType.Receipt) throw new ValidationFailedException("سند العربون سند قبض فقط.");
        if (existing != null && existing.DepositStatus != "open")
            throw new ConflictException("عربون مخصوم من فاتورة بيع؛ لا يُعدَّل.");

        var vehicle = await _db.Set<ERP.Core.Models.CarShowroom.Vehicle>().AsNoTracking().FirstOrDefaultAsync(v => v.Id == r.DepositVehicleId, ct)
            ?? throw new ValidationFailedException(Messages.VehicleNotFound);
        if (vehicle.Status is ERP.Core.Models.CarShowroom.VehicleStatus.Sold or ERP.Core.Models.CarShowroom.VehicleStatus.WrittenOff)
            throw new ConflictException("المركبة مباعة أو مشطوبة؛ لا يُقبض عليها عربون.");
        if (vehicle.Status is ERP.Core.Models.CarShowroom.VehicleStatus.InTransit or ERP.Core.Models.CarShowroom.VehicleStatus.Cancelled)
            throw new ConflictException(string.Format(Messages.VehicleNotInStock, vehicle.ChassisNumber));
        if (r.DepositCustomerId.HasValue && !await _db.Set<Customer>().AnyAsync(c => c.Id == r.DepositCustomerId, ct))
            throw new ValidationFailedException(Messages.CustomerNotFound);
        var otherCustomer = await _db.Set<Voucher>().AnyAsync(v => v.DepositVehicleId == r.DepositVehicleId && v.DepositStatus == "open"
            && (existing == null || v.Id != existing.Id) && v.DepositCustomerId != r.DepositCustomerId, ct);
        if (otherCustomer) throw new ConflictException("المركبة محجوزة بعربون عميل آخر.");
        // حجز قائم لعميل آخر يمنع قبض عربون من غيره
        var reservation = await ERP.Service.Services.CarShowroom.VehicleReservations.ActiveAsync(_db, r.DepositVehicleId.Value, ct);
        if (reservation is { CustomerId: not null } && reservation.CustomerId != r.DepositCustomerId && (existing == null || reservation.DepositVoucherId != existing.Id))
            throw new ConflictException(string.Format(Messages.VehicleAlreadyReservedFor, reservation.CustomerName, reservation.ExpiresAt));

        var depositsAccount = (await ERP.Service.Services.CarShowroom.SalesCharges.SettingsAsync(_db, ct)).CustomerDepositsAccount;
        await DefaultAccounts.EnsureAsync(_db, ct, depositsAccount);
        r.PartyAccountCode = depositsAccount;
        r.VatAmount = 0;
        r.Allocations.Clear();
    }

    /// <summary>حذف العربون يفك إمساكه بالحجز؛ السيارة تعود متاحة إن لم يبقَ عربون مفتوح ولا عقد قائم ولا حجز فعّال.</summary>
    private async Task ReleaseVehicleAsync(Guid vehicleId, Guid voucherId, CancellationToken ct)
    {
        var reserved = await ERP.Service.Services.CarShowroom.VehicleReservations.UnholdAsync(_db, vehicleId, null, voucherId, "حذف سند العربون", ct);
        if (reserved) return;
        var vehicle = await _db.Set<ERP.Core.Models.CarShowroom.Vehicle>().FirstOrDefaultAsync(v => v.Id == vehicleId, ct);
        if (vehicle is not { Status: ERP.Core.Models.CarShowroom.VehicleStatus.Reserved }) return;
        var stillHeld = await _db.Set<Voucher>().AnyAsync(v => v.DepositVehicleId == vehicleId && v.DepositStatus == "open", ct)
            || await _db.Set<ERP.Core.Models.CarShowroom.CarSalesContract>().AnyAsync(c => c.VehicleId == vehicleId
                && c.Status != ERP.Core.Models.CarShowroom.SalesContractStatus.Cancelled && c.Status != ERP.Core.Models.CarShowroom.SalesContractStatus.Draft
                && c.Status != ERP.Core.Models.CarShowroom.SalesContractStatus.Returned, ct);
        if (stillHeld) return;
        vehicle.Status = ERP.Core.Models.CarShowroom.VehicleStatus.Available;
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// اعتماد طرق الدفع المختارة: طريقة السند (غير المجزأ) تحدّد حساب الخزينة ونوع الدفع، وكل دفعة مجزأة نوعها من طريقتها.
    /// السند تحصيل/صرف فوري فلا تُقبل فيه طريقة آجلة.
    /// </summary>
    private async Task ApplyPaymentMethodsAsync(CreateVoucherDto r, CancellationToken ct)
    {
        if (r.IsSplitPayment)
        {
            r.PaymentMethodCode = null;
            foreach (var s in r.PaymentSplits.Where(s => !string.IsNullOrWhiteSpace(s.PaymentMethodCode)))
            {
                await PaymentMethodRules.AccountForAsync(_db, s.PaymentMethodCode, null, ct);
                s.Method = await PaymentMethodRules.MethodForAsync(_db, s.Method, s.PaymentMethodCode, ct);
            }
            return;
        }
        var chosen = await PaymentMethodRules.RequireAsync(_db, r.PaymentMethodCode, ct);
        if (chosen == null) return;
        r.TreasuryAccountCode = (await PaymentMethodRules.AccountForAsync(_db, chosen.Code, r.TreasuryAccountCode, ct))!;
        r.PaymentMethodCode = chosen.Code;
        r.PaymentMethod = chosen.Type switch { "cash" => "cash", "card" => "bank_card", "cheque" => "cheque", _ => "bank_transfer" };
    }

    private static void Validate(CreateVoucherDto r)
    {
        var errors = new List<string>();
        if (r.Amount <= 0) errors.Add(Messages.VoucherAmountMustBePositive);
        if (string.IsNullOrWhiteSpace(r.PartyName)) errors.Add(Messages.PartyNameRequired);
        if (string.IsNullOrWhiteSpace(r.PartyAccountCode)) errors.Add(Messages.PartyAccountRequired);
        if (!r.IsSplitPayment && string.IsNullOrWhiteSpace(r.TreasuryAccountCode)) errors.Add(Messages.TreasuryAccountRequired);
        if (r.IsSplitPayment && PaymentSplitRules.TotalProblem(r.PaymentSplits.Sum(s => s.Amount), r.Amount) is { } totalProblem)
            errors.Add(totalProblem);
        if (r.IsSplitPayment) PaymentSplitRules.EnsureDistinctMethods(r.PaymentSplits.Select(s => (s.Method, s.PaymentMethodCode)));
        if (r.VatAmount < 0 || (r.VatAmount > 0 && r.VatAmount >= r.Amount)) errors.Add(Messages.VoucherVatInvalid);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);
    }

    /// <summary>
    /// يتحقق من توزيع السند على الفواتير ويملأ أرقامها: فواتير آجلة مرحّلة للطرف نفسه (قبض ← مبيعات، صرف ← مشتريات)،
    /// كل مبلغ لا يتجاوز المتبقي على فاتورته، والمجموع لا يتجاوز صافي السند. والضريبة المتضمَّنة لمصروف/إيراد مباشر لا لسداد ذمة.
    /// </summary>
    private async Task PrepareAllocationsAsync(CreateVoucherDto r, Guid? voucherId, CancellationToken ct)
    {
        var partyAccount = await _db.Set<Account>().AsNoTracking().Where(a => a.Code == r.PartyAccountCode)
            .Select(a => new { a.LinkedEntityType, a.LinkedEntityId }).FirstOrDefaultAsync(ct);
        var isPartyLedger = partyAccount?.LinkedEntityType is LinkedEntityType.Customer or LinkedEntityType.Supplier;
        if (r.VatAmount > 0 && isPartyLedger) throw new ValidationFailedException(Messages.VoucherVatNotForPartySettlement);
        if (r.Allocations.Count == 0) return;

        var errors = new List<string>();
        if (!isPartyLedger) errors.Add(Messages.AllocationNeedsPartyAccount);
        if (r.Allocations.Any(a => a.Amount <= 0)) errors.Add(Messages.AllocationAmountsMustBePositive);
        if (r.Allocations.GroupBy(a => a.InvoiceId).Any(g => g.Count() > 1)) errors.Add(Messages.AllocationInvoiceRepeated);
        if (r.Allocations.Sum(a => a.Amount) - (r.Amount - r.VatAmount) > 0.005m) errors.Add(Messages.AllocationsExceedVoucher);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);

        var ids = r.Allocations.Select(a => a.InvoiceId).ToList();
        var kind = r.Type == VoucherType.Receipt ? InvoiceKind.Sales : InvoiceKind.Purchase;
        var invoices = await _db.Set<InvoiceBase>().AsNoTracking().Where(i => ids.Contains(i.Id))
            .Select(i => new { i.Id, i.InvoiceNumber, i.Kind, i.Status, i.PartyId }).ToDictionaryAsync(i => i.Id, ct);
        var balances = await InvoiceBalances.ForAsync(_db, ids, voucherId, ct);
        foreach (var a in r.Allocations)
        {
            if (!invoices.TryGetValue(a.InvoiceId, out var invoice) || invoice.Status != "posted" || invoice.Kind != kind || invoice.PartyId != partyAccount!.LinkedEntityId)
                throw new ValidationFailedException(Messages.AllocationInvoiceNotForParty);
            var due = balances.GetValueOrDefault(a.InvoiceId)?.AmountDue ?? 0;
            if (a.Amount - due > 0.005m) throw new ValidationFailedException(string.Format(Messages.AllocationExceedsInvoiceDue, invoice.InvoiceNumber, due));
            a.InvoiceNumber = invoice.InvoiceNumber;
        }
    }

    /// <summary>
    /// السند المركّب: يتحقق من سطوره ويكمّلها (الحساب الفرعي بمعرّفه واسمه، والفاتورة برقمها)، ثم يشتق منها رأس السند:
    /// المبلغ = مجموع السطور، والضريبة = مجموع ضرائبها، والتوزيع على الفواتير = السطور المربوطة بفاتورة (مبلغ السطر كاملاً)،
    /// وحساب الطرف في الرأس = حساب أول سطر (للعرض والربط القديم). كل فاتورة: آجلة مرحّلة لطرف حساب سطرها، ومبلغها لا يتجاوز متبقيها.
    /// </summary>
    private async Task PrepareCompoundAsync(CreateVoucherDto r, Guid? voucherId, CancellationToken ct)
    {
        if (!r.IsCompound)
        {
            r.Lines.Clear();
            return;
        }
        if (r.DepositVehicleId.HasValue) throw new ValidationFailedException(Messages.VoucherCompoundNoDeposit);
        if (r.Lines.Count == 0) throw new ValidationFailedException(Messages.VoucherLinesRequired);
        foreach (var l in r.Lines)
        {
            l.Amount = Math.Round(l.Amount, 2, MidpointRounding.AwayFromZero);
            l.VatAmount = Math.Round(l.VatAmount, 2, MidpointRounding.AwayFromZero);
            if (l.Amount <= 0 || l.VatAmount < 0 || l.VatAmount >= l.Amount || (string.IsNullOrWhiteSpace(l.AccountCode) && l.AccountId == null))
                throw new ValidationFailedException(Messages.VoucherLinesInvalid);
        }

        var ids = r.Lines.Where(l => l.AccountId.HasValue).Select(l => l.AccountId!.Value).Distinct().ToList();
        var codes = r.Lines.Where(l => !l.AccountId.HasValue).Select(l => l.AccountCode.Trim()).Distinct().ToList();
        var accounts = await _db.Set<Account>().AsNoTracking().Where(a => ids.Contains(a.Id) || codes.Contains(a.Code))
            .Select(a => new { a.Id, a.Code, a.NameAr, a.IsGroup, a.LinkedEntityType, a.LinkedEntityId }).ToListAsync(ct);
        var accountIds = accounts.Select(a => a.Id).ToList();
        var parents = (await _db.Set<Account>().AsNoTracking().Where(a => a.ParentAccountId != null && accountIds.Contains(a.ParentAccountId.Value))
            .Select(a => a.ParentAccountId!.Value).Distinct().ToListAsync(ct)).ToHashSet();

        var partyType = r.Type == VoucherType.Receipt ? LinkedEntityType.Customer : LinkedEntityType.Supplier;
        var kind = r.Type == VoucherType.Receipt ? InvoiceKind.Sales : InvoiceKind.Purchase;
        var invoiceIds = r.Lines.Where(l => l.InvoiceId.HasValue).Select(l => l.InvoiceId!.Value).ToList();
        if (invoiceIds.Count != invoiceIds.Distinct().Count()) throw new ValidationFailedException(Messages.VoucherLineInvoiceRepeated);
        var invoices = invoiceIds.Count == 0 ? new Dictionary<Guid, (string Number, InvoiceKind Kind, string Status, Guid? PartyId)>()
            : (await _db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id))
                .Select(i => new { i.Id, i.InvoiceNumber, i.Kind, i.Status, i.PartyId }).ToListAsync(ct))
                .ToDictionary(i => i.Id, i => (Number: i.InvoiceNumber, i.Kind, i.Status, i.PartyId));
        var balances = await InvoiceBalances.ForAsync(_db, invoiceIds, voucherId, ct);

        var lineNo = 0;
        foreach (var l in r.Lines)
        {
            var account = l.AccountId.HasValue ? accounts.FirstOrDefault(a => a.Id == l.AccountId) : accounts.FirstOrDefault(a => a.Code == l.AccountCode.Trim());
            if (account == null || account.IsGroup || parents.Contains(account.Id))
                throw new ValidationFailedException(string.Format(Messages.VoucherLineAccountNotPostable, l.AccountCode));
            var isParty = account.LinkedEntityType is LinkedEntityType.Customer or LinkedEntityType.Supplier;
            if (l.VatAmount > 0 && isParty) throw new ValidationFailedException(Messages.VoucherVatNotForPartySettlement);
            l.LineNo = ++lineNo;
            l.AccountId = account.Id;
            l.AccountCode = account.Code;
            l.AccountName = account.NameAr;
            l.Description = (l.Description ?? string.Empty).Trim();
            if (l.Description.Length > 500) l.Description = l.Description[..500];
            l.InvoiceNumber = null;
            if (l.InvoiceId is not Guid invoiceId) continue;

            if (account.LinkedEntityType != partyType) throw new ValidationFailedException(Messages.VoucherLineInvoiceNeedsParty);
            if (!invoices.TryGetValue(invoiceId, out var invoice) || invoice.Status != "posted" || invoice.Kind != kind || invoice.PartyId != account.LinkedEntityId)
                throw new ValidationFailedException(Messages.AllocationInvoiceNotForParty);
            var due = balances.GetValueOrDefault(invoiceId)?.AmountDue ?? 0;
            if (l.Amount - due > 0.005m) throw new ValidationFailedException(string.Format(Messages.AllocationExceedsInvoiceDue, invoice.Number, due));
            l.InvoiceNumber = invoice.Number;
        }

        r.Amount = r.Lines.Sum(l => l.Amount);
        r.VatAmount = r.Lines.Sum(l => l.VatAmount);
        r.CostCenterId = null;
        r.PartyAccountCode = r.Lines[0].AccountCode;
        r.PartyAccountId = r.Lines[0].AccountId;
        if (string.IsNullOrWhiteSpace(r.PartyName)) r.PartyName = r.Lines[0].AccountName ?? r.Lines[0].AccountCode;
        r.Allocations = r.Lines.Where(l => l.InvoiceId.HasValue)
            .Select(l => new VoucherAllocationDto { InvoiceId = l.InvoiceId!.Value, InvoiceNumber = l.InvoiceNumber, Amount = l.Amount }).ToList();
    }

    private async Task<string> ResolveModuleAsync(CreateVoucherDto r, CancellationToken ct, string? fallback = null)
    {
        if (r.DepositVehicleId.HasValue) return PlatformModules.CarShowroom;
        if (r.Allocations.Count > 0)
        {
            var invoiceIds = r.Allocations.Select(a => a.InvoiceId).ToList();
            var modules = await _db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id))
                .Select(i => i.Module).Distinct().ToListAsync(ct);
            if (modules.Count > 1) throw new ValidationFailedException("لا يمكن توزيع السند على فواتير من وحدات مختلفة.");
            if (modules.Count == 1) return modules[0];
        }

        var requested = (r.Module ?? fallback ?? PlatformModules.Accounting).Trim().ToLowerInvariant();
        if (!PlatformModules.All.Contains(requested)) throw new ValidationFailedException("وحدة السند غير معروفة.");
        return requested;
    }

    private async Task PostAsync(Voucher voucher, CreateVoucherDto r, CancellationToken token)
    {
        // معرّفات حسابي الطرف والخزينة من السند نفسه (تُكمَّل من رموزه قبل البناء)
        await _db.SyncAccountReferencesAsync(token);
        var sameTreasury = string.Equals(voucher.TreasuryAccountCode, r.TreasuryAccountCode, StringComparison.OrdinalIgnoreCase);
        var treasury = r.IsSplitPayment && r.PaymentSplits.Count > 0
            ? await SplitsToTreasuryAsync(r.PaymentSplits, voucher.WarehouseId, token)
            : new List<PaymentPosting> { new(r.TreasuryAccountCode, r.Amount, sameTreasury ? voucher.TreasuryAccountId : null) };
        var sameParty = string.Equals(voucher.PartyAccountCode, r.PartyAccountCode, StringComparison.OrdinalIgnoreCase);

        var title = (voucher.Type, voucher.IsCompound) switch
        {
            (VoucherType.Receipt, true) => "سند قبض مركّب",
            (VoucherType.Receipt, false) => "سند قبض",
            (_, true) => "سند صرف مركّب",
            _ => "سند صرف",
        };
        var posted = await _posting.PostVoucherAsync(new VoucherPostingRequest
        {
            Module = voucher.Module, Date = voucher.Date,
            Description = $"{title} {voucher.VoucherNumber} - {voucher.PartyName}",
            VoucherId = voucher.Id, VoucherNumber = voucher.VoucherNumber, Type = voucher.Type,
            PartyAccountCode = r.PartyAccountCode, PartyAccountId = sameParty ? voucher.PartyAccountId : null, Treasury = treasury, VatAmount = r.VatAmount, CostCenterId = voucher.CostCenterId,
            // سطر القيد يحمل بيان السطر، وإلا بيان السند
            Lines = voucher.IsCompound
                ? r.Lines.Select(l => new VoucherPostingLine(l.AccountCode, l.AccountId, l.Amount, l.VatAmount, l.CostCenterId,
                    string.IsNullOrWhiteSpace(l.Description) ? null : l.Description)).ToList()
                : new(),
        }, token);

        voucher.JournalEntryId = posted.JournalEntryId;
        await _db.SaveChangesAsync(token);
    }

    /// <summary>الدفعات بطرقها؛ النقد بلا صندوق محدد على صندوق موقع السند.</summary>
    private async Task<List<PaymentPosting>> SplitsToTreasuryAsync(List<VoucherPaymentSplitDto> splits, Guid? warehouseId, CancellationToken ct)
    {
        var methods = await _db.Set<PaymentMethodItem>().AsNoTracking().ToListAsync(ct);
        var siteCash = (await PostingAccounts.SiteRefsAsync(_db, warehouseId, ct)).Cash;
        var (codes, ids) = (await SystemAccounts.MapAsync(_db, ct), await SystemAccounts.IdMapAsync(_db, ct));
        return splits.Select(s =>
        {
            var account = TreasuryResolver.ResolveRef(s.Method, methods, code: s.PaymentMethodCode, siteCash: siteCash, systemCodes: codes, systemIds: ids);
            return new PaymentPosting(account.Code, s.Amount, account.Id);
        }).ToList();
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var voucher = await _db.Set<Voucher>().Include(v => v.PaymentSplits).Include(v => v.Allocations).Include(v => v.Lines).FirstOrDefaultAsync(v => v.Id == id, token)
                ?? throw new NotFoundException(Messages.VoucherNotFound);
            // السند المرحَّل يُحذف مع قيده وأسطره نهائياً (بلا قيد عكسي) ضمن معاملة واحدة.
            if (voucher.DepositStatus == "applied") throw new ConflictException("عربون مخصوم من فاتورة بيع؛ لا يُحذف. يُصحَّح بمرتجع الفاتورة.");
            if (voucher.DepositVehicleId.HasValue && voucher.DepositStatus != "open") throw new ConflictException(Messages.DepositNotOpen);
            if (voucher.JournalEntryId.HasValue) await _posting.DeleteEntryAsync(voucher.JournalEntryId.Value, token);
            await DocumentAttachmentService.RemoveForOwnersAsync(_db, VoucherReceiptAttachmentOwner.Type, new[] { id }, token);
            _db.RemoveRange(voucher.PaymentSplits);
            _db.RemoveRange(voucher.Allocations); // الفواتير الموزَّع عليها تعود بمتبقّيها
            _db.RemoveRange(voucher.Lines);
            _db.Remove(voucher);
            await _db.SaveChangesAsync(token);
            if (voucher.DepositVehicleId.HasValue) await ReleaseVehicleAsync(voucher.DepositVehicleId.Value, voucher.Id, token);
            await _audit.LogAsync("VOUCHER_DELETED", nameof(Voucher), id.ToString(), $"حذف السند {voucher.VoucherNumber} بمبلغ {voucher.Amount:0.00} وحذف قيده", token);
        }, ct);
}
