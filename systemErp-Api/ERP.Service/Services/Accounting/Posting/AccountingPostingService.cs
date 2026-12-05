using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// المحرك المحاسبي المركزي: كل الوحدات التشغيلية تستدعيه ولا تبني قيوداً بنفسها. يتحقق من صحة القيد
/// (توازن، حسابات موجودة وورقية، تاريخ في فترة غير مقفلة)، يرقّمه، يحدّث أرصدة الحسابات وأرصدة العملاء/الموردين/البنوك المرتبطة.
/// لا يبدأ معاملة بنفسه: يعمل داخل معاملة المتصل (ITransactionRunner) ليبقى الأثر كله ذرّياً.
/// </summary>
public class AccountingPostingService : IAccountingPostingService
{
    private const decimal Tolerance = 0.005m;
    private const string ReversalSource = "reversal";

    private readonly ErpDbContext _db;
    private readonly INumberSequenceService _numbers;
    private readonly IPeriodLock _periods;
    private readonly ISubscriptionEntitlements _entitlements;

    public AccountingPostingService(ErpDbContext db, INumberSequenceService numbers, IPeriodLock periods, ISubscriptionEntitlements entitlements)
    {
        _db = db; _numbers = numbers; _periods = periods; _entitlements = entitlements;
    }

    public async Task<PostingResult> PostAsync(GenericPostingRequest request, CancellationToken ct = default)
    {
        if (request.ReplaceEntryId is { } replaceId) return await ReplaceDocumentEntryAsync(replaceId, request, ct);
        await _periods.EnsureOpenAsync(request.Date, ct);
        var prepared = await PrepareAsync(request, ct);
        var balancesBefore = BalancesOf(prepared);
        var entry = new JournalEntry
        {
            Module = ResolveModule(request.Module, request.SourceType),
            EntryNumber = await _numbers.AssignAsync(new DocumentNumberRequest
            {
                Key = "journal_entry", DefaultPrefix = "JE-", WarehouseId = request.WarehouseId, Date = request.Date,
                ManualNumber = request.ManualNumber, UserEntered = request.UserEntered,
                Exists = (n, c) => _db.Set<JournalEntry>().AnyAsync(e => e.EntryNumber == n, c),
            }, ct),
            Date = request.Date,
            Description = request.Description,
            ReferenceType = request.SourceType ?? "manual",
            ReferenceId = request.SourceId,
            ReferenceNumber = request.SourceNumber,
            SourceType = request.SourceType,
            SourceReferenceId = request.SourceId,
            Status = JournalEntryStatus.Posted,
        };
        Attach(entry, prepared);
        _db.Add(entry);
        await EnsureTreasuryPolicyAsync(request, prepared, balancesBefore, ct);
        await SyncLinkedEntityBalancesAsync(_db, prepared.Accounts, ct);
        await _db.SaveChangesAsync(ct);
        return new PostingResult(entry.Id, entry.EntryNumber);
    }

    public async Task ReplaceManualAsync(Guid journalEntryId, GenericPostingRequest request, CancellationToken ct = default)
    {
        var entry = await LoadManualAsync(journalEntryId, ct);
        EnsureNotReconciled(entry);
        await _periods.EnsureOpenAsync(entry.Date, ct);   // لا يُسحب قيد من فترة مقفلة
        await _periods.EnsureOpenAsync(request.Date, ct); // ولا يُنقل إليها
        var prepared = await PrepareAsync(request, ct);
        var balancesBefore = BalancesOf(prepared);
        await UnapplyAsync(entry, ct);
        _db.RemoveRange(entry.Lines);
        entry.Lines.Clear();
        entry.Date = request.Date;
        entry.Description = request.Description;
        entry.Module = ResolveModule(request.Module ?? entry.Module, request.SourceType);
        Attach(entry, prepared);
        await EnsureTreasuryPolicyAsync(request, prepared, balancesBefore, ct);
        await SyncLinkedEntityBalancesAsync(_db, prepared.Accounts, ct);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// تعديل قيد مستند مرحّل في مكانه (نفس الرقم والمعرّف): يُلغى أثر أسطره القديمة على الأرصدة وتُستبدل بالجديدة.
    /// فترته القديمة والجديدة يجب أن تكونا مفتوحتين، والقيد المطابَق مع البنك أو المعكوس لا يُعدَّل.
    /// </summary>
    private async Task<PostingResult> ReplaceDocumentEntryAsync(Guid entryId, GenericPostingRequest request, CancellationToken ct)
    {
        var entry = await _db.Set<JournalEntry>().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == entryId, ct)
            ?? throw new NotFoundException(Messages.JournalEntryNotFound);
        if (entry.Status == JournalEntryStatus.Reversed) throw new ConflictException(Messages.ReversedEntryCannotBeEdited);
        EnsureNotReconciled(entry);
        await _periods.EnsureOpenAsync(entry.Date, ct);
        await _periods.EnsureOpenAsync(request.Date, ct);
        var prepared = await PrepareAsync(request, ct);
        var balancesBefore = BalancesOf(prepared);
        await UnapplyAsync(entry, ct);
        _db.RemoveRange(entry.Lines);
        entry.Lines.Clear();
        entry.Date = request.Date;
        entry.Description = request.Description;
        entry.Module = ResolveModule(request.Module ?? entry.Module, request.SourceType);
        entry.ReferenceNumber = request.SourceNumber;
        Attach(entry, prepared);
        await EnsureTreasuryPolicyAsync(request, prepared, balancesBefore, ct);
        await SyncLinkedEntityBalancesAsync(_db, prepared.Accounts, ct);
        await _db.SaveChangesAsync(ct);
        return new PostingResult(entry.Id, entry.EntryNumber);
    }

    /// <summary>قيد طوبقت إحدى حركاته مع كشف البنك لا يُعدَّل ولا يُحذف (يُعكس بقيد جديد)، وإلا اختلّت التسوية المعتمدة.</summary>
    private static void EnsureNotReconciled(JournalEntry entry)
    {
        if (entry.Lines.Any(l => l.BankReconciliationId != null)) throw new ConflictException(Messages.JournalEntryReconciled);
    }

    /// <summary>
    /// حذف نهائي لقيد يدوي (إعدام لا إلغاء): بلا قيد عكسي، يُسحب أثره من أرصدة الحسابات والكيانات المرتبطة ثم يُمسح مع أسطره.
    /// القيد اليدوي المعكوس سابقاً يُحذف مع قيده العكسي (أثرهما معاً صفر فلا تتغير الأرصدة). القيد العكسي وحده والآلي والمطابق
    /// مع البنك لا يُحذف، ولا ما في فترة مقفلة. يعمل داخل معاملة المتصل.
    /// </summary>
    public async Task PurgeManualAsync(Guid journalEntryId, CancellationToken ct = default)
    {
        var entry = await _db.Set<JournalEntry>().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == journalEntryId, ct)
            ?? throw new NotFoundException(Messages.JournalEntryNotFound);
        if (entry.SourceType == ReversalSource) throw new ConflictException(Messages.ReversalEntryIsAuditTrail);
        if (!IsManual(entry.SourceType)) throw new ConflictException(Messages.JournalEntryOwnedByDocument);
        await RemoveWithReversalAsync(entry, ct);
    }

    /// <summary>
    /// حذف قيد مستند يُحذف (فاتورة، سند، تسوية مخزون...): يُمسح القيد وأسطره نهائياً بلا قيد عكسي ولا بديل، ويُسحب أثره من الأرصدة.
    /// إن كان معكوساً من قبل يُحذف قيده العكسي معه. قيد الإقفال والقيد العكسي وحده لا يُحذفان، ولا قيد في فترة مقفلة أو مطابَق
    /// مع البنك. مراجع المستندات إليه تُفرَّغ. يعمل داخل معاملة المتصل، فيُحذف المستند وقيده معاً أو لا شيء.
    /// </summary>
    public async Task DeleteEntryAsync(Guid journalEntryId, CancellationToken ct = default)
    {
        var entry = await _db.Set<JournalEntry>().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == journalEntryId, ct);
        if (entry == null) return; // حُذف من قبل (مسار حذف متداخل)
        if (entry.SourceType == ReversalSource) throw new ConflictException(Messages.ReversalEntryIsAuditTrail);
        if (entry.SourceType == FiscalPeriodService.ClosingSource) throw new ConflictException(Messages.ClosingEntryCannotBeDeleted);
        await RemoveWithReversalAsync(entry, ct);
    }

    /// <summary>يحذف القيد وقيده العكسي إن وُجد: تحقق الفترة والمطابقة، سحب الأثر من الأرصدة، تفريغ المراجع، ثم المسح.</summary>
    private async Task RemoveWithReversalAsync(JournalEntry entry, CancellationToken ct)
    {
        var chain = new List<JournalEntry> { entry };
        var reversal = await _db.Set<JournalEntry>().Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.SourceType == ReversalSource && e.SourceReferenceId == entry.Id, ct);
        if (reversal != null) chain.Add(reversal);
        foreach (var e in chain)
        {
            EnsureNotReconciled(e);
            await _periods.EnsureOpenAsync(e.Date, ct);
        }
        foreach (var e in chain.Where(e => e.Status != JournalEntryStatus.Draft)) await UnapplyAsync(e, ct);
        foreach (var e in chain) await DetachReferencesAsync(e.Id, ct);
        foreach (var e in chain)
        {
            _db.RemoveRange(e.Lines);
            _db.Remove(e);
        }
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// يفرّغ كل مرجع إلى القيد المحذوف (أعمدة *JournalEntryId في المستندات والحركات): المتتبَّع في الذاكرة، والمخزَّن بتحديث مباشر.
    /// المفاتيح الأجنبية إلى القيد مقيّدة (Restrict)، فبدون ذلك يُرفض الحذف، والمراجع بلا مفتاح تبقى معلّقة على قيد غير موجود.
    /// </summary>
    private async Task DetachReferencesAsync(Guid entryId, CancellationToken ct)
    {
        foreach (var tracked in _db.ChangeTracker.Entries().Where(t => t.State != EntityState.Deleted && t.Entity is not JournalEntryLine and not JournalEntry))
            foreach (var p in tracked.Properties.Where(p => IsEntryReference(p.Metadata) && p.CurrentValue is Guid g && g == entryId))
                p.CurrentValue = null;

        foreach (var type in _db.Model.GetEntityTypes().Where(t => t.ClrType != typeof(JournalEntryLine) && t.ClrType != typeof(JournalEntry)))
            foreach (var property in type.GetDeclaredProperties().Where(IsEntryReference))
                foreach (var mapping in property.GetTableColumnMappings())
                {
                    var table = mapping.Column.Table;
                    // أسماء الجدول والعمود من نموذج EF نفسه (لا من مدخل مستخدم)، والقيمة معامل {0}: لا حقن ممكن.
                    var name = table.Schema == null ? $"[{table.Name}]" : $"[{table.Schema}].[{table.Name}]";
                    var sql = "UPDATE " + name + " SET [" + mapping.Column.Name + "] = NULL WHERE [" + mapping.Column.Name + "] = {0}";
                    await _db.Database.ExecuteSqlRawAsync(sql, new object[] { entryId }, ct);
                }
    }

    private static bool IsEntryReference(IReadOnlyProperty p) => p.ClrType == typeof(Guid?) && p.Name.EndsWith("JournalEntryId", StringComparison.Ordinal);

    /// <summary>القيد اليدوي فقط. القيد الآلي يتبع مستنده (فاتورة، سند، جرد...)، وتعديله أو إلغاؤه وحده يفصل الدفاتر عن المستند والمخزون.</summary>
    private async Task<JournalEntry> LoadManualAsync(Guid id, CancellationToken ct)
    {
        var entry = await _db.Set<JournalEntry>().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(Messages.JournalEntryNotFound);
        if (entry.Status == JournalEntryStatus.Reversed) throw new ConflictException(Messages.ReversedEntryCannotBeEdited);
        if (entry.SourceType == "reversal") throw new ConflictException(Messages.ReversalEntryIsAuditTrail);
        if (!IsManual(entry.SourceType)) throw new ConflictException(Messages.JournalEntryOwnedByDocument);
        return entry;
    }

    /// <summary>قيد أُنشئ من شاشة القيود (القيود القديمة قد تكون بلا مصدر).</summary>
    public static bool IsManual(string? sourceType) => sourceType is null or "manual";

    private sealed record Prepared(List<PostingLine> Lines, List<Account> Accounts, Dictionary<string, Account> ByCode, Dictionary<Guid, Account> ById, decimal TotalDebit, decimal TotalCredit);

    private async Task<Prepared> PrepareAsync(GenericPostingRequest request, CancellationToken ct)
    {
        var raw = request.Lines.Where(l => l.Debit != 0 || l.Credit != 0).ToList();
        if (raw.Count < 2) throw new ValidationFailedException(Messages.JournalEntryNeedsTwoLines);
        if (raw.Any(l => l.Debit < 0 || l.Credit < 0 || (l.Debit > 0 && l.Credit > 0)))
            throw new ValidationFailedException(Messages.LineMustBeDebitOrCredit);

        var rawDebit = raw.Sum(l => l.Debit);
        var rawCredit = raw.Sum(l => l.Credit);
        if (Math.Abs(rawDebit - rawCredit) > Tolerance)
            throw new ValidationFailedException(string.Format(Messages.JournalEntryUnbalanced, rawDebit, rawCredit));

        // التقريب لهللة يسبق كل شيء: الأسطر المحفوظة والأرصدة والإجماليات كلها بالقيم المقرّبة نفسها،
        // وكسر التقريب (المتبقي بعد اجتياز فحص التوازن أعلاه) يُحمَّل على أكبر سطر في الجانب الأصغر فيتوازن القيد تماماً.
        var lines = BalanceRounding(raw.Select(l => l with { Debit = Round(l.Debit), Credit = Round(l.Credit) })
            .Where(l => l.Debit != 0 || l.Credit != 0).ToList());
        if (lines.Count < 2) throw new ValidationFailedException(Messages.JournalEntryNeedsTwoLines);
        var totalDebit = lines.Sum(l => l.Debit);
        var totalCredit = lines.Sum(l => l.Credit);
        if (totalDebit != totalCredit)
            throw new ValidationFailedException(string.Format(Messages.JournalEntryUnbalanced, totalDebit, totalCredit));

        PostingDiagnostics.RecordCodeOnly(_db.CurrentTenantId, request.SourceType, lines.Where(l => l.AccountId == null).Select(l => l.AccountCode));
        // الحساب بمعرّفه الثابت إن أُعطي، وإلا برمزه الحالي؛ ثم يحمل كل سطر الحقلين (الرمز الحالي) فلا يُعتمد على الرمز بعدها
        var (accounts, resolved) = await ResolveAccountsAsync(lines, ct);
        lines = resolved;
        var ids = accounts.Select(a => a.Id).ToList();
        var parentIds = await _db.Set<Account>().Where(a => a.ParentAccountId != null && ids.Contains(a.ParentAccountId.Value))
            .Select(a => a.ParentAccountId!.Value).Distinct().ToListAsync(ct);
        var parents = accounts.Where(a => parentIds.Contains(a.Id)).Select(a => a.Code).ToList();
        parents = parents.Union(accounts.Where(a => a.IsGroup).Select(a => a.Code)).ToList(); // الرئيسي لا يُرحَّل عليه ولو بلا فروع بعد
        if (parents.Count > 0)
            throw new ValidationFailedException(Messages.CannotPostToParentAccountPrefix + string.Join(", ", parents));

        // الحساب الموقوف لا تُرحَّل عليه حركة جديدة؛ قيدا العكس والإقفال صورة لحركات قائمة فيُسمح بهما
        if (request.SourceType is not (ReversalSource or FiscalPeriodService.ClosingSource)
            && accounts.FirstOrDefault(a => !a.IsActive) is { } inactive)
            throw new ValidationFailedException(string.Format(Messages.AccountInactiveNamed, inactive.Code, inactive.NameAr));

        var byCode = accounts.ToDictionary(a => a.Code);
        // مركز اختاره المستخدم لحساب في قيد المستند يحلّ محل مركز أسطره، ثم تُطبَّق قواعد المراكز عليه كأي مركز
        if (request.CostCenterByAccount.Count > 0)
            lines = lines.Select(l => request.CostCenterByAccount.TryGetValue(l.AccountCode, out var center) ? l with { CostCenterId = center } : l).ToList();
        lines = await ApplyCostCenterPolicyAsync(request, lines, byCode, ct);
        return new Prepared(lines, accounts, byCode, accounts.ToDictionary(a => a.Id), totalDebit, totalCredit);
    }

    /// <summary>
    /// يحل حسابات الأسطر داخل المنشأة: بالمعرّف إن أُعطي (ويُرفض رمز مُعطى معه لحساب آخر)، وإلا بالرمز. الحساب غير الموجود يُرفض.
    /// </summary>
    private async Task<(List<Account> Accounts, List<PostingLine> Lines)> ResolveAccountsAsync(List<PostingLine> lines, CancellationToken ct)
    {
        var ids = lines.Where(l => l.AccountId.HasValue).Select(l => l.AccountId!.Value).Distinct().ToList();
        var codes = lines.Where(l => !l.AccountId.HasValue).Select(l => l.AccountCode).Distinct().ToList();
        var accounts = await _db.Set<Account>().Where(a => ids.Contains(a.Id) || codes.Contains(a.Code)).ToListAsync(ct);
        var byId = accounts.ToDictionary(a => a.Id);
        var byCode = accounts.ToDictionary(a => a.Code, StringComparer.OrdinalIgnoreCase);
        var missing = ids.Where(id => !byId.ContainsKey(id)).Select(id => id.ToString())
            .Concat(codes.Where(c => !byCode.ContainsKey(c))).ToList();
        if (missing.Count > 0) throw new ValidationFailedException(Messages.AccountsNotFoundPrefix + string.Join(", ", missing));

        var result = lines.Select(l =>
        {
            var account = l.AccountId is { } id ? byId[id] : byCode[l.AccountCode];
            if (l.AccountId.HasValue && !string.IsNullOrEmpty(l.AccountCode) && !string.Equals(l.AccountCode, account.Code, StringComparison.OrdinalIgnoreCase))
                throw new ConflictException(string.Format(Messages.AccountReferenceConflict, nameof(PostingLine), nameof(PostingLine.AccountId), account.Code, l.AccountCode));
            return l with { AccountId = account.Id, AccountCode = account.Code };
        }).ToList();
        var used = result.Select(l => l.AccountId!.Value).ToHashSet();
        return (accounts.Where(a => used.Contains(a.Id)).ToList(), result);
    }

    /// <summary>
    /// مراكز التكلفة على الخادم لكل ترحيل: المركز موجود في المنشأة ونشط، والحساب الإلزامي لا يُرحَّل بلا مركز.
    /// الحساب غير المحلَّل بمراكز: يُرفض مركزه في القيد اليدوي (اختيار صريح من المستخدم)، ويُسقط من قيد المستند
    /// لأن المستند يمرّر مركز سطره لكل ما يخصّه ولا يعرف إعداد كل حساب.
    /// قيدا العكس والإقفال صورة لحركات قائمة: يحملان مراكزها كما هي ولو تغيّر إعداد الحساب أو أُوقف المركز بعدها،
    /// وإلا بقي أثر القيد الأصلي في تقارير المراكز أو تعذّر الإقفال.
    /// </summary>
    private async Task<List<PostingLine>> ApplyCostCenterPolicyAsync(GenericPostingRequest request, List<PostingLine> lines,
        Dictionary<string, Account> byCode, CancellationToken ct)
    {
        if (request.SourceType is ReversalSource or FiscalPeriodService.ClosingSource) return lines;
        var manual = IsManual(request.SourceType);
        // باقة بلا مراكز التكلفة (نزلت إليها منشأة كانت تلزم بها حسابات): الإلزام لا يُفرض، فلا يتعذّر الترحيل بلا مركز يُختار
        var centersInPlan = (await _entitlements.GetAsync(ct)).HasFeature(PlanFeatures.CostCenters);
        // المركز الافتراضي للحساب يُسند للسطر الذي جاء بلا مركز، إن كان المركز نشطاً (الموقوف لا يُسند تلقائياً)
        var defaults = byCode.Values.Where(a => a.DefaultCostCenterId.HasValue && a.CostCenterPolicy != CostCenterPolicy.None)
            .Select(a => a.DefaultCostCenterId!.Value).Distinct().ToList();
        var activeDefaults = !centersInPlan || defaults.Count == 0 ? new HashSet<Guid>()
            : (await _db.Set<CostCenter>().AsNoTracking().Where(c => defaults.Contains(c.Id) && c.IsActive).Select(c => c.Id).ToListAsync(ct)).ToHashSet();
        var result = new List<PostingLine>(lines.Count);
        foreach (var raw in lines)
        {
            var account = byCode[raw.AccountCode];
            var line = !raw.CostCenterId.HasValue && account.DefaultCostCenterId is { } fallback && activeDefaults.Contains(fallback)
                ? raw with { CostCenterId = fallback } : raw;
            switch (account.CostCenterPolicy)
            {
                case CostCenterPolicy.None when line.CostCenterId.HasValue:
                    if (manual) throw new ValidationFailedException(string.Format(Messages.CostCenterNotAllowedForAccount, account.Code, account.NameAr));
                    result.Add(line with { CostCenterId = null });
                    continue;
                case CostCenterPolicy.Required when !line.CostCenterId.HasValue && centersInPlan:
                    throw new ValidationFailedException(string.Format(Messages.CostCenterRequiredForAccount, account.Code, account.NameAr));
            }
            result.Add(line);
        }
        await CostCenterRules.EnsureUsableAsync(_db, result.Select(l => l.CostCenterId), ct, requireActive: !request.AllowInactiveCostCenters);
        return result;
    }

    /// <summary>
    /// يوزّع فرق التقريب بعد تقريب كل سطر: مجموع أسطر مقرّبة قد يختلف بهللات عن الجانب الآخر وإن توازن القيد قبل التقريب.
    /// الفرق يُضاف لأكبر سطر في الجانب الأصغر (أقل أثر نسبي)، فيُحفظ القيد متوازناً بلا فرق.
    /// </summary>
    internal static List<PostingLine> BalanceRounding(List<PostingLine> lines)
    {
        var diff = lines.Sum(l => l.Debit) - lines.Sum(l => l.Credit);
        if (diff == 0) return lines;
        var creditSide = diff > 0; // المدين أكبر: يُزاد الدائن
        var target = lines.Select((l, i) => (l, i)).Where(x => creditSide ? x.l.Credit > 0 : x.l.Debit > 0)
            .OrderByDescending(x => creditSide ? x.l.Credit : x.l.Debit).Select(x => (int?)x.i).FirstOrDefault();
        if (target == null) return lines; // جانب بلا أسطر: يرفضه فحص التوازن عند المتصل
        var t = lines[target.Value];
        lines[target.Value] = creditSide ? t with { Credit = t.Credit + diff } : t with { Debit = t.Debit - diff };
        return lines;
    }

    /// <summary>الأسطر في p مقرّبة مسبقاً؛ الرصيد يتحرك بما يُحفظ في السطر تماماً فيبقى = مجموع حركات الحساب.</summary>
    private static void Attach(JournalEntry entry, Prepared p)
    {
        entry.TotalDebit = p.TotalDebit;
        entry.TotalCredit = p.TotalCredit;
        foreach (var l in p.Lines)
        {
            entry.Lines.Add(new JournalEntryLine
            {
                // المعرّف هو المرجع؛ الرمز والاسم لقطة تاريخية وقت الترحيل
                AccountId = l.AccountId, AccountCode = l.AccountCode, AccountName = p.ById[l.AccountId!.Value].NameAr,
                Debit = l.Debit, Credit = l.Credit, Notes = l.Notes, CostCenterId = l.CostCenterId,
            });
            ApplyToBalance(p.ById[l.AccountId!.Value], l.Debit, l.Credit);
        }
    }

    public async Task<PostingResult> PostSaleAsync(SalePostingRequest r, CancellationToken ct = default)
    {
        var accounts = await PostingAccounts.SettingsAsync(_db, ct);
        // الدوري: لا تكلفة مع البيع (تُستنتج من بضاعة آخر المدة)، إلا مستنداً بحساب مخزون محدد يدوياً (السيارات) فيبقى بتكلفته
        var periodic = r.InventoryAccountCode == null && accounts.IsPeriodic(r.Date);
        var total = r.NetAmount + r.ExciseTaxAmount + r.VatAmount;
        var payments = ValidatePayments(r.Payments, total);
        var receivable = total - payments.Sum(p => p.Amount);

        var lines = new List<PostingLine>();
        var party = AccountRef.Of(r.PartyAccountCode, r.PartyAccountId);
        if (party != null)
            lines.AddRange(ThroughParty(party.Value, total, payments, partyIsDebit: true));
        else
        {
            foreach (var p in payments) lines.Add(PostingLine.For(p.Treasury, p.Amount, 0));
            if (receivable > Tolerance)
                lines.Add(PostingLine.For(RequireParty(party, Messages.PartyCustomer), receivable, 0));
        }
        // حسابات الموقع: مبيعاته وتكلفة إيراده ومخزونه (الحساب المحدد في المستند أو سطره يتقدم). المرتجع على حساب المرتجعات إن ضُبط،
        // وإلا مبيعات الموقع. كل جزء من الإيراد والتكلفة على موقعه (سطر من موقع آخر على حسابات موقعه)، والفارغ = موقع الطلب
        var costLines = periodic ? new List<CostCenterAmount>() : CostLines(r).ToList();
        var sites = new Dictionary<Guid, (AccountRef Revenue, AccountRef Cogs, AccountRef Inventory)>();
        foreach (var siteId in r.RevenueLines.Select(l => l.WarehouseId).Concat(costLines.Select(l => l.WarehouseId))
                     .Select(w => w ?? r.WarehouseId).Append(r.WarehouseId).Distinct())
        {
            var site = await PostingAccounts.SiteRefsAsync(_db, siteId, ct);
            sites[siteId ?? Guid.Empty] = (
                AccountRef.Of(r.RevenueAccountCode, r.RevenueAccountId)
                    ?? (site.Sales != null && !(r.IsReturn && accounts.SalesReturnsAccountCode != null) ? site.Sales.Value : accounts.SalesRevenueRef(r.IsReturn)),
                AccountRef.Of(r.CogsAccountCode, r.CogsAccountId) ?? site.Cogs ?? accounts.CogsRef(),
                AccountRef.Of(r.InventoryAccountCode, r.InventoryAccountId) ?? await accounts.InventoryRefAsync(_db, siteId, ct));
        }
        (AccountRef Revenue, AccountRef Cogs, AccountRef Inventory) SiteOf(Guid? warehouseId) => sites[(warehouseId ?? r.WarehouseId) ?? Guid.Empty];
        lines.AddRange(RevenueLines(r, w => SiteOf(w).Revenue));
        if (r.ExciseTaxAmount > 0) lines.Add(PostingLine.For(accounts.OutputExciseRef(), 0, r.ExciseTaxAmount));
        if (r.VatAmount > 0) lines.Add(PostingLine.For(accounts.OutputVatRef(), 0, r.VatAmount));
        foreach (var cost in costLines)
        {
            var (_, cogs, inventoryAccount) = SiteOf(cost.WarehouseId);
            if (cost.Amount > 0)
            {
                lines.Add(PostingLine.For(cogs, cost.Amount, 0, null, cost.CostCenterId));
                lines.Add(PostingLine.For(inventoryAccount, 0, cost.Amount, null, cost.CostCenterId));
            }
            else if (cost.Amount < 0) // تغيّر قيمة المخزون عكس الاتجاه المعتاد (إعادة تسعير الرصيد)
            {
                lines.Add(PostingLine.For(inventoryAccount, -cost.Amount, 0, null, cost.CostCenterId));
                lines.Add(PostingLine.For(cogs, 0, -cost.Amount, null, cost.CostCenterId));
            }
        }
        var request = Build(r.Date, r.Description, r.SourceType, r.SourceId, r.SourceNumber, lines, r.IsReturn);
        request.WarehouseId = r.WarehouseId;
        request.Module = r.Module;
        request.ReplaceEntryId = r.ReplaceEntryId;
        request.CostCenterByAccount = r.CostCenterByAccount;
        return await PostAsync(request, ct);
    }

    /// <summary>
    /// الإيراد موزّعاً على حساب ومركز تكلفة كل سطر (مجمَّعاً)، أو سطراً واحداً بحساب المستند. الجزء بلا حساب على حساب موقعه
    /// (<paramref name="fallback"/> بموقع الجزء، والفارغ = موقع الطلب).
    /// </summary>
    private static IEnumerable<PostingLine> RevenueLines(SalePostingRequest r, Func<Guid?, AccountRef> fallback)
    {
        if (r.RevenueLines.Count == 0) return new[] { PostingLine.For(fallback(null), 0, r.NetAmount, null, r.CostCenterId) };
        if (Math.Abs(r.RevenueLines.Sum(l => l.Amount) - r.NetAmount) > Tolerance)
            throw new ValidationFailedException(Messages.RevenueLinesMustEqualNet);
        return r.RevenueLines.Where(l => l.Amount != 0)
            .GroupBy(l => (Account: AccountRef.Of(l.AccountCode, l.AccountId) ?? fallback(l.WarehouseId), l.CostCenterId))
            .Select(g => PostingLine.For(g.Key.Account, 0, g.Sum(l => l.Amount), null, g.Key.CostCenterId));
    }

    /// <summary>التكلفة موزّعة على مراكز أسطرها ومواقعها (مجمَّعة لكل مركز وموقع)، أو مبلغاً واحداً بلا مركز على موقع الطلب.</summary>
    private static IEnumerable<CostCenterAmount> CostLines(SalePostingRequest r)
    {
        if (r.CostLines.Count == 0) return new[] { new CostCenterAmount(null, r.CostAmount) };
        if (Math.Abs(r.CostLines.Sum(l => l.Amount) - r.CostAmount) > Tolerance)
            throw new ValidationFailedException(Messages.CostCenterSharesMismatch);
        return r.CostLines.GroupBy(l => (l.CostCenterId, l.WarehouseId))
            .Select(g => new CostCenterAmount(g.Key.CostCenterId, g.Sum(l => l.Amount), g.Key.WarehouseId));
    }

    /// <summary>
    /// حصص المراكز من مستند المشتريات (مجمَّعة لكل مركز، ومخزون كل حصة محسوماً)، أو حصة واحدة بمركز المستند.
    /// مجاميع الحصص يجب أن تطابق مبالغ المستند وإلا اختلّ القيد بين المراكز. <paramref name="atDocumentValue"/>: الأصناف بصافيها في المستند
    /// لا بتغيّر قيمة المخزون (الجرد الدوري: لا فرق سعر).
    /// </summary>
    private static List<PurchaseCostCenterShare> PurchaseShares(PurchasePostingRequest r, decimal inventory, bool atDocumentValue)
    {
        if (r.CostCenterShares.Count == 0) return new() { new(r.CostCenterId, r.NetAmount, r.ExpenseAmount, inventory) };
        var shares = r.CostCenterShares.GroupBy(s => (s.CostCenterId, s.WarehouseId))
            .Select(g => new PurchaseCostCenterShare(g.Key.CostCenterId, g.Sum(s => s.Net), g.Sum(s => s.Expense),
                g.Sum(s => atDocumentValue ? s.Net - s.Expense : s.Inventory ?? s.Net - s.Expense), g.Key.WarehouseId))
            .ToList();
        if (shares.Any(s => s.Expense < 0)
            || Math.Abs(shares.Sum(s => s.Net) - r.NetAmount) > Tolerance
            || Math.Abs(shares.Sum(s => s.Expense) - r.ExpenseAmount) > Tolerance
            || Math.Abs(shares.Sum(s => s.Inventory!.Value) - inventory) > Tolerance)
            throw new ValidationFailedException(Messages.CostCenterSharesMismatch);
        return shares;
    }

    public async Task<PostingResult> PostPurchaseAsync(PurchasePostingRequest r, CancellationToken ct = default)
    {
        var accounts = await PostingAccounts.SettingsAsync(_db, ct);
        var total = r.NetAmount + r.VatAmount;
        var payments = ValidatePayments(r.Payments, total);
        var payable = total - payments.Sum(p => p.Amount);

        // الخدمات على حساب مصروف لا على المخزون؛ والمخزون بقيمته الفعلية، وما زاد أو نقص عنها فرق سعر
        // المخزون الدفتري قد يكون سالباً (شراء بآخر سعر أقل أعاد تسعير الرصيد كله بأقل من قيمته)
        if (r.ExpenseAmount < 0 || r.ExpenseAmount - r.NetAmount > Tolerance)
            throw new ValidationFailedException(Messages.PurchaseAmountsInvalid);
        // الدوري: الأصناف على حساب المشتريات (والمرتجع على مردوداتها) بسعر المستند، ولا يُمس حساب المخزون داخل الفترة
        var periodic = r.InventoryAccountCode == null && accounts.IsPeriodic(r.Date);
        var inventory = periodic ? r.NetAmount - r.ExpenseAmount : r.InventoryAmount ?? r.NetAmount - r.ExpenseAmount;
        var varianceAccount = AccountRef.Of(r.VarianceAccountCode, r.VarianceAccountId) ?? accounts.SystemRef(DefaultAccounts.PurchasePriceVariance);
        var expenseAccount = AccountRef.Of(r.ExpenseAccountCode, r.ExpenseAccountId) ?? accounts.SystemRef(DefaultAccounts.PurchasedServices);

        // كل مركز بمخزونه وخدماته وفرق سعره: لا يُنسب مركز سطر لأسطر غيره. ومخزون كل حصة على حساب موقعها (الفارغ = موقع الطلب)
        var shares = PurchaseShares(r, inventory, atDocumentValue: periodic);
        var inventoryAccounts = new Dictionary<Guid, AccountRef>();
        foreach (var siteId in shares.Select(s => s.WarehouseId ?? r.WarehouseId).Append(r.WarehouseId).Distinct())
            inventoryAccounts[siteId ?? Guid.Empty] = AccountRef.Of(r.InventoryAccountCode, r.InventoryAccountId)
                ?? (periodic ? (r.IsReturn ? accounts.PurchaseReturnsRef() : accounts.PurchasesRef()) : await accounts.InventoryRefAsync(_db, siteId, ct));
        var lines = new List<PostingLine>();
        foreach (var share in shares)
        {
            var inventoryAccount = inventoryAccounts[(share.WarehouseId ?? r.WarehouseId) ?? Guid.Empty];
            var shareInventory = share.Inventory!.Value;
            var shareVariance = share.Net - share.Expense - shareInventory;
            if (shareInventory > 0) lines.Add(PostingLine.For(inventoryAccount, shareInventory, 0, null, share.CostCenterId));
            else if (shareInventory < 0) lines.Add(PostingLine.For(inventoryAccount, 0, -shareInventory, null, share.CostCenterId));
            if (share.Expense > 0) lines.Add(PostingLine.For(expenseAccount, share.Expense, 0, null, share.CostCenterId));
            if (shareVariance > 0) lines.Add(PostingLine.For(varianceAccount, shareVariance, 0, null, share.CostCenterId));
            else if (shareVariance < 0) lines.Add(PostingLine.For(varianceAccount, 0, -shareVariance, null, share.CostCenterId));
        }
        if (r.VatAmount > 0) lines.Add(PostingLine.For(accounts.InputVatRef(), r.VatAmount, 0));
        var party = AccountRef.Of(r.PartyAccountCode, r.PartyAccountId);
        if (party != null)
            lines.AddRange(ThroughParty(party.Value, total, payments, partyIsDebit: false));
        else
        {
            foreach (var p in payments) lines.Add(PostingLine.For(p.Treasury, 0, p.Amount));
            if (payable > Tolerance)
                lines.Add(PostingLine.For(RequireParty(party, Messages.PartySupplier), 0, payable));
        }
        var request = Build(r.Date, r.Description, r.SourceType, r.SourceId, r.SourceNumber, lines, r.IsReturn);
        request.WarehouseId = r.WarehouseId;
        request.Module = r.Module;
        request.ReplaceEntryId = r.ReplaceEntryId;
        request.CostCenterByAccount = r.CostCenterByAccount;
        return await PostAsync(request, ct);
    }

    /// <summary>
    /// مستند طرف معروف (عميل/مورد) يُقيَّد كاملاً على حسابه ثم يُسدَّد المدفوع منه: صافي الطرف هو الآجل وحده كما كان،
    /// لكن حركته تظهر في ميزان المراجعة وكشف حسابه ولو دُفع المستند كله نقداً.
    /// </summary>
    private static IEnumerable<PostingLine> ThroughParty(AccountRef party, decimal total, List<PaymentPosting> payments, bool partyIsDebit)
    {
        yield return partyIsDebit ? PostingLine.For(party, total, 0) : PostingLine.For(party, 0, total);
        foreach (var p in payments)
        {
            yield return partyIsDebit ? PostingLine.For(party, 0, p.Amount) : PostingLine.For(party, p.Amount, 0);
            yield return partyIsDebit ? PostingLine.For(p.Treasury, p.Amount, 0) : PostingLine.For(p.Treasury, 0, p.Amount);
        }
    }

    public async Task<PostingResult> PostVoucherAsync(VoucherPostingRequest r, CancellationToken ct = default)
    {
        var accounts = await PostingAccounts.SettingsAsync(_db, ct);
        if (r.Treasury.Count == 0 || r.Treasury.Any(t => t.Amount <= 0))
            throw new ValidationFailedException(Messages.TreasuryAccountAndPositiveAmountRequired);
        var total = r.Treasury.Sum(t => t.Amount);
        if (r.Lines.Count > 0) return await PostCompoundVoucherAsync(r, accounts, total, ct);
        var party = RequireParty(AccountRef.Of(r.PartyAccountCode, r.PartyAccountId), Messages.PartyGeneric);

        // الضريبة المتضمَّنة تُفصل عن الطرف: مدخلات عند الصرف ومخرجات عند القبض
        if (r.VatAmount < 0 || r.VatAmount >= total) throw new ValidationFailedException(Messages.VoucherVatInvalid);
        var net = total - r.VatAmount;

        var lines = new List<PostingLine>();
        if (r.Type == VoucherType.Receipt)
        {
            foreach (var t in r.Treasury) lines.Add(PostingLine.For(t.Treasury, t.Amount, 0));
            lines.Add(PostingLine.For(party, 0, net, null, r.CostCenterId));
            if (r.VatAmount > 0) lines.Add(PostingLine.For(accounts.OutputVatRef(), 0, r.VatAmount));
        }
        else
        {
            lines.Add(PostingLine.For(party, net, 0, null, r.CostCenterId));
            if (r.VatAmount > 0) lines.Add(PostingLine.For(accounts.InputVatRef(), r.VatAmount, 0));
            foreach (var t in r.Treasury) lines.Add(PostingLine.For(t.Treasury, 0, t.Amount));
        }
        var type = r.Type == VoucherType.Receipt ? "receipt_voucher" : "payment_voucher";
        return await PostAsync(new GenericPostingRequest
        {
            Module = r.Module, Date = r.Date, Description = r.Description, SourceType = type, SourceId = r.VoucherId, SourceNumber = r.VoucherNumber, Lines = lines,
        }, ct);
    }

    /// <summary>
    /// قيد السند المركّب: الخزينة (أو دفعاتها) في جهة، وكل حساب مقابل سطراً بصافيه ومركز تكلفته وبيانه في الجهة الأخرى،
    /// والضرائب المتضمَّنة مجمَّعة في حساب الضريبة (مخرجات للقبض، مدخلات للصرف). مجموع السطور يجب أن يساوي الخزينة فيتوازن القيد.
    /// </summary>
    private async Task<PostingResult> PostCompoundVoucherAsync(VoucherPostingRequest r, AccountingSettings accounts, decimal total, CancellationToken ct)
    {
        if (r.Lines.Any(l => l.Amount <= 0 || l.VatAmount < 0 || l.VatAmount >= l.Amount || (string.IsNullOrWhiteSpace(l.AccountCode) && l.AccountId == null)))
            throw new ValidationFailedException(Messages.VoucherLinesInvalid);
        if (Math.Abs(r.Lines.Sum(l => l.Amount) - total) > Tolerance) throw new ValidationFailedException(Messages.VoucherLinesTotalMismatch);
        var vat = r.Lines.Sum(l => l.VatAmount);
        var receipt = r.Type == VoucherType.Receipt;

        var lines = new List<PostingLine>();
        if (receipt) foreach (var t in r.Treasury) lines.Add(PostingLine.For(t.Treasury, t.Amount, 0));
        foreach (var l in r.Lines)
        {
            var net = l.Amount - l.VatAmount;
            lines.Add(new PostingLine(l.AccountCode ?? string.Empty, receipt ? 0 : net, receipt ? net : 0, l.Notes, l.CostCenterId, l.AccountId));
        }
        if (vat > 0) lines.Add(receipt ? PostingLine.For(accounts.OutputVatRef(), 0, vat) : PostingLine.For(accounts.InputVatRef(), vat, 0));
        if (!receipt) foreach (var t in r.Treasury) lines.Add(PostingLine.For(t.Treasury, 0, t.Amount));

        return await PostAsync(new GenericPostingRequest
        {
            Module = r.Module, Date = r.Date, Description = r.Description, SourceType = receipt ? "receipt_voucher" : "payment_voucher",
            SourceId = r.VoucherId, SourceNumber = r.VoucherNumber, Lines = lines,
        }, ct);
    }

    public async Task<PostingResult> ReverseAsync(Guid journalEntryId, string? reason = null, CancellationToken ct = default)
    {
        var original = await _db.Set<JournalEntry>().Include(e => e.Lines).FirstOrDefaultAsync(e => e.Id == journalEntryId, ct)
            ?? throw new NotFoundException(Messages.JournalEntryNotFound);
        if (original.Status == JournalEntryStatus.Reversed) throw new ConflictException(Messages.JournalEntryAlreadyReversed);
        if (original.SourceType == "reversal") throw new ConflictException(Messages.CannotReverseReversalEntry);
        // قيد في فترة مقفلة لا يُعكس: مستنده (سند، فاتورة، مصروف...) جزء من فترة أُقفلت وربما قُدِّم إقرارها الضريبي،
        // وعكسه بتاريخ اليوم مع تعديل المستند أو حذفه يغيّر أرقام تلك الفترة. التصحيح بمستند جديد في الفترة المفتوحة.
        await _periods.EnsureOpenAsync(original.Date, ct);

        // العكس على الحساب نفسه بمعرّفه (الرمز المحفوظ في السطر لقطة قد تكون تغيّرت بعد إعادة الترقيم)
        var lines = original.Lines.Select(l => l.AccountId is { } id
            ? new PostingLine(string.Empty, l.Credit, l.Debit, l.Notes, l.CostCenterId, id)
            : new PostingLine(l.AccountCode, l.Credit, l.Debit, l.Notes, l.CostCenterId)).ToList();
        var result = await PostAsync(new GenericPostingRequest
        {
            Date = original.Date, // العكس في فترة القيد نفسها فيُلغى أثره فيها
            Description = $"عكس القيد {original.EntryNumber}" + (string.IsNullOrWhiteSpace(reason) ? "" : $" - {reason}"),
            Module = original.Module, SourceType = ReversalSource, SourceId = original.Id, SourceNumber = original.EntryNumber, Lines = lines,
        }, ct);

        original.Status = JournalEntryStatus.Reversed;
        await _db.SaveChangesAsync(ct);
        return result;
    }

    // ---------- مساعدات ----------
    private static GenericPostingRequest Build(DateTime date, string description, string sourceType, Guid sourceId, string sourceNumber,
        List<PostingLine> lines, bool reverse)
        => new()
        {
            Date = date,
            Description = string.IsNullOrWhiteSpace(description) ? $"{sourceType} {sourceNumber}" : description,
            SourceType = sourceType, SourceId = sourceId, SourceNumber = sourceNumber,
            Lines = reverse ? lines.Select(l => l with { Debit = l.Credit, Credit = l.Debit }).ToList() : lines,
            AllowInactiveCostCenters = reverse,
        };

    private static string ResolveModule(string? module, string? sourceType)
    {
        if (!string.IsNullOrWhiteSpace(module))
        {
            var normalized = module.Trim().ToLowerInvariant();
            if (PlatformModules.All.Contains(normalized)) return normalized;
            throw new ValidationFailedException("وحدة القيد غير معروفة.");
        }

        if (sourceType?.StartsWith("car_", StringComparison.OrdinalIgnoreCase) == true) return PlatformModules.CarShowroom;
        if (sourceType?.StartsWith("pos_", StringComparison.OrdinalIgnoreCase) == true) return PlatformModules.Pos;
        if (sourceType is "payroll" or "employee_loan" or "end_of_service") return PlatformModules.Hr;
        return PlatformModules.Accounting;
    }

    private static List<PaymentPosting> ValidatePayments(List<PaymentPosting> payments, decimal total)
    {
        if (total < 0) throw new ValidationFailedException(Messages.DocumentTotalCannotBeNegative);
        if (payments.Any(p => p.Amount <= 0 || (string.IsNullOrWhiteSpace(p.TreasuryAccountCode) && p.TreasuryAccountId == null)))
            throw new ValidationFailedException(Messages.PaymentAmountsMustBePositiveWithAccount);
        if (payments.Sum(p => p.Amount) - total > Tolerance)
            throw new ValidationFailedException(Messages.PaidExceedsDocumentTotal);
        return payments;
    }

    private static AccountRef RequireParty(AccountRef? party, string who)
        => party ?? throw new ValidationFailedException(string.Format(Messages.PartyAccountRequiredForCredit, who));

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    private static Dictionary<Guid, decimal> BalancesOf(Prepared p) => p.Accounts.ToDictionary(a => a.Id, a => a.Balance);

    /// <summary>
    /// سياسة الرصيد السالب للخزينة (AUD-05): بعد تطبيق القيد على الأرصدة، يُرفض إن نزل بحساب نقدية مشمول تحت الصفر أو زاد سالبه
    /// (المقارنة بالرصيد قبل القيد، وفي الاستبدال قبل سحب القيد القديم: تعديل لا يزيد السالب يُقبل). قيود العكس والإقفال والأرصدة
    /// الافتتاحية صورة لحركات قائمة أو بداية الدفاتر فلا تُمنع. يعمل داخل معاملة المتصل، فالرفض يُلغي المستند كله.
    /// </summary>
    private async Task EnsureTreasuryPolicyAsync(GenericPostingRequest request, Prepared p, Dictionary<Guid, decimal> before, CancellationToken ct)
    {
        if (request.SourceType is ReversalSource or FiscalPeriodService.ClosingSource or OpeningBalances.SourceType) return;
        var dropped = p.Accounts.Where(a => a.IsDebitNature && a.Balance < -Tolerance && a.Balance < before[a.Id] - Tolerance).ToList();
        if (dropped.Count == 0) return;
        // منشأة قديمة بلا صف إعدادات لم تشملها الهجرة بسياستها: تبقى على السلوك السابق حتى يُحفظ لها إعداد
        var policy = await _db.Set<AccountingSettings>().AsNoTracking().Select(s => s.NegativeTreasuryPolicy).FirstOrDefaultAsync(ct)
            ?? NegativeTreasuryPolicies.Allow;
        if (policy == NegativeTreasuryPolicies.Allow) return;
        var chart = await TreasuryAccounts.LoadAsync(_db, ct);
        var violating = dropped.FirstOrDefault(a => policy == NegativeTreasuryPolicies.ProhibitAll
            ? chart.IsCash(a.Code)
            : chart.IsCashBox(a.Code, a.LinkedEntityType == LinkedEntityType.Bank));
        if (violating != null)
            throw new ValidationFailedException(string.Format(Messages.NegativeTreasuryBalance, violating.Code, violating.NameAr,
                violating.Balance.ToString("#,0.00", System.Globalization.CultureInfo.InvariantCulture)));
    }

    /// <summary>الرصيد الطبيعي: مدين الطبيعة = مدين - دائن، ودائن الطبيعة = دائن - مدين.</summary>
    internal static void ApplyToBalance(Account account, decimal debit, decimal credit)
        => account.Balance += account.IsDebitNature ? debit - credit : credit - debit;

    /// <summary>رصيد العميل/المورد/البنك المرتبط يتبع رصيد حسابه (مع رصيده الافتتاحي القديم إن وُجد).</summary>
    internal static async Task SyncLinkedEntityBalancesAsync(ErpDbContext db, IEnumerable<Account> touched, CancellationToken ct)
    {
        foreach (var a in touched.Where(a => a.LinkedEntityId.HasValue && a.LinkedEntityType is > LinkedEntityType.General))
        {
            var id = a.LinkedEntityId!.Value;
            switch (a.LinkedEntityType)
            {
                case LinkedEntityType.Customer:
                    var c = await db.Set<Customer>().FirstOrDefaultAsync(x => x.Id == id, ct);
                    if (c != null) c.CurrentBalance = OpeningBalances.Current(a.Balance, c.OpeningBalance, c.OpeningEntryId);
                    break;
                case LinkedEntityType.Supplier:
                    var s = await db.Set<Supplier>().FirstOrDefaultAsync(x => x.Id == id, ct);
                    if (s != null) s.CurrentBalance = OpeningBalances.Current(a.Balance, s.OpeningBalance, s.OpeningEntryId);
                    break;
                case LinkedEntityType.Bank:
                    var b = await db.Set<BankEntity>().FirstOrDefaultAsync(x => x.Id == id, ct);
                    if (b != null) b.CurrentBalance = OpeningBalances.Current(a.Balance, b.OpeningBalance, b.OpeningEntryId);
                    break;
            }
        }
    }

    /// <summary>يسحب أثر قيد قائم من الأرصدة (للتعديل/الحذف الداخلي للقيود اليدوية).</summary>
    private async Task UnapplyAsync(JournalEntry entry, CancellationToken ct)
    {
        // بالمعرّف (الرمز في السطر لقطة)؛ سطر قديم لم يُحل معرّفه يبقى بالرمز كما كان
        var ids = entry.Lines.Where(l => l.AccountId.HasValue).Select(l => l.AccountId!.Value).Distinct().ToList();
        var codes = entry.Lines.Where(l => !l.AccountId.HasValue).Select(l => l.AccountCode).Distinct().ToList();
        var accounts = await _db.Set<Account>().Where(a => ids.Contains(a.Id) || codes.Contains(a.Code)).ToListAsync(ct);
        var byId = accounts.ToDictionary(a => a.Id);
        var byCode = accounts.ToDictionary(a => a.Code);
        foreach (var l in entry.Lines)
            if ((l.AccountId is { } id ? byId.GetValueOrDefault(id) : byCode.GetValueOrDefault(l.AccountCode)) is { } acc)
                ApplyToBalance(acc, -l.Debit, -l.Credit);
        await SyncLinkedEntityBalancesAsync(_db, accounts, ct);
    }
}
