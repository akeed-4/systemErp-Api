using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// القوائم المالية الرسمية: الدخل، المركز المالي، التدفقات النقدية. كلها من سطور القيود المرحّلة في فترتها
/// (لا من الأرصدة الجارية)، ولكل قائمة عمود مقارنة اختياري بفترة أخرى.
/// </summary>
public class FinancialStatementService : IFinancialStatementService
{
    private const string YearClosingSource = "year_closing";
    private const string ReversalSource = "reversal";

    private readonly ErpDbContext _db;
    public FinancialStatementService(ErpDbContext db) => _db = db;

    private sealed record Movement(string Code, decimal Net);

    /// <summary>
    /// صافي (مدين − دائن) لكل حساب في [from, to] شاملاً اليومين؛ from الفارغ = منذ البداية.
    /// استبعاد الإقفال يشمل عكس قيد الإقفال (إعادة فتح السنة)، وإلا حُسب إيراد السنة ومصروفها مرتين.
    /// </summary>
    private async Task<List<Movement>> NetByAccountAsync(DateTime? from, DateTime to, bool excludeYearClosing, string? module, CancellationToken ct,
        List<Guid>? costCenters = null, Guid? warehouseId = null)
    {
        var q = from l in IncomeLines(@from, to, excludeYearClosing, module, costCenters, warehouseId)
                group l by l.AccountCode into g
                select new { Code = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) };
        var movements = (await q.ToListAsync(ct)).Select(m => new Movement(m.Code, m.Debit - m.Credit)).ToList();
        if (warehouseId is { } site)
        {
            var start = @from?.Date;
            var end = to.Date.AddDays(1);
            var depreciation = await (from d in _db.Set<FixedAssetDepreciation>().AsNoTracking()
                                      join e in _db.Set<JournalEntry>().AsNoTracking() on d.JournalEntryId equals e.Id
                                      join line in LedgerLines.Current(_db) on e.Id equals line.JournalEntryId
                                      where d.WarehouseId == site && e.Date < end && (start == null || e.Date >= start)
                                            && (costCenters == null || (d.CostCenterId != null && costCenters.Contains(d.CostCenterId.Value)))
                                            && line.Debit > line.Credit
                                      group line by line.AccountCode into grouped
                                      select new { Code = grouped.Key, Amount = grouped.Sum(x => x.Debit - x.Credit) }).ToListAsync(ct);
            movements.AddRange(depreciation.Select(d => new Movement(d.Code, d.Amount)));
        }
        return movements;
    }

    /// <summary>سطور القيود في الفترة بمرشّحات التقرير؛ مرشّح المراكز (المركز وفروعه) يُبقي سطوره وحدها.</summary>
    private IQueryable<JournalEntryLine> IncomeLines(DateTime? from, DateTime to, bool excludeYearClosing, string? module, List<Guid>? costCenters,
        Guid? warehouseId = null)
    {
        var end = to.Date.AddDays(1);
        var start = @from;
        var moduleScope = ReportModuleScope.Normalize(module);
        var entries = _db.Set<JournalEntry>().AsNoTracking();
        return from l in LedgerLines.Current(_db)
                join e in ReportModuleScope.Entries(entries, moduleScope) on l.JournalEntryId equals e.Id
                where e.Date < end && (start == null || e.Date >= start)
                      && (!excludeYearClosing || (e.SourceType != YearClosingSource
                          && !(e.SourceType == ReversalSource && entries.Any(o => o.Id == e.SourceReferenceId && o.SourceType == YearClosingSource))))
                      && (!warehouseId.HasValue || (e.WarehouseId == warehouseId && e.SourceType != "fixed_asset_depreciation"))
                      && (costCenters == null || (l.CostCenterId != null && costCenters.Contains(l.CostCenterId.Value)))
                select l;
    }

    private Task<Dictionary<string, Account>> AccountsAsync(CancellationToken ct)
        => _db.Set<Account>().AsNoTracking().ToDictionaryAsync(a => a.Code, ct);

    /// <summary>يبني قسماً من مبالغ الفترة ومبالغ المقارنة لحسابات يختارها <paramref name="include"/>، بإشارة القسم.</summary>
    private static StatementSectionDto Section(Dictionary<string, Account> accounts, IEnumerable<Movement> current, IEnumerable<Movement>? comparative,
        Func<Account, bool> include, int sign)
    {
        var lines = new Dictionary<string, StatementLineDto>();
        void Add(IEnumerable<Movement> movements, Action<StatementLineDto, decimal> assign)
        {
            foreach (var m in movements)
            {
                if (m.Net == 0 || !accounts.TryGetValue(m.Code, out var account) || !include(account)) continue;
                if (!lines.TryGetValue(m.Code, out var line))
                    lines[m.Code] = line = new StatementLineDto { AccountCode = account.Code, NameAr = account.NameAr, NameEn = account.NameEn };
                assign(line, DocumentPricing.Round(sign * m.Net));
            }
        }
        Add(current, (line, amount) => line.Amount += amount);
        if (comparative != null) Add(comparative, (line, amount) => line.Comparative += amount);

        var ordered = lines.Values.Where(l => l.Amount != 0 || l.Comparative != 0).OrderBy(l => l.AccountCode, StringComparer.Ordinal).ToList();
        return new StatementSectionDto { Lines = ordered, Total = ordered.Sum(l => l.Amount), Comparative = ordered.Sum(l => l.Comparative) };
    }

    private static StatementSectionDto Total(params (StatementSectionDto Section, int Sign)[] parts)
        => new() { Total = parts.Sum(p => p.Sign * p.Section.Total), Comparative = parts.Sum(p => p.Sign * p.Section.Comparative) };

    private static void EnsurePeriod(DateTime from, DateTime to)
    {
        if (to.Date < from.Date) throw new ValidationFailedException(Messages.PeriodEndBeforeStart);
    }

    // ---------------- قائمة الدخل ----------------
    public async Task<IncomeStatementDto> GetIncomeStatementAsync(DateTime from, DateTime to, DateTime? compareFrom, DateTime? compareTo, string? module = null,
        Guid? costCenterId = null, Guid? warehouseId = null, CancellationToken ct = default)
    {
        EnsurePeriod(from, to);
        if (warehouseId is { } site) _db.EnsureWarehouseAllowed(site);
        var compare = compareFrom.HasValue && compareTo.HasValue;
        if (compare) EnsurePeriod(compareFrom!.Value, compareTo!.Value);

        var accounts = await AccountsAsync(ct);
        var isCostOfSales = await CostOfSalesRuleAsync(accounts, ct);
        var centers = await CostCenterRules.ScopeAsync(_db, costCenterId, ct);
        var current = await NetByAccountAsync(from.Date, to, excludeYearClosing: true, module, ct, centers, warehouseId);
        var previous = compare ? await NetByAccountAsync(compareFrom!.Value.Date, compareTo!.Value, excludeYearClosing: true, module, ct, centers, warehouseId) : null;

        var statement = new IncomeStatementDto
        {
            From = from.Date, To = to.Date, CompareFrom = compare ? compareFrom!.Value.Date : null, CompareTo = compare ? compareTo!.Value.Date : null,
            CostCenterId = costCenterId, WarehouseId = warehouseId,
            Revenue = Section(accounts, current, previous, a => a.Type == AccountCategory.Revenue && !isCostOfSales(a), -1),
            CostOfSales = Section(accounts, current, previous, isCostOfSales, 1),
            OperatingExpenses = Section(accounts, current, previous, a => a.Type == AccountCategory.Expense && !isCostOfSales(a), 1),
        };
        statement.GrossProfit = Total((statement.Revenue, 1), (statement.CostOfSales, -1));
        statement.NetProfit = Total((statement.GrossProfit, 1), (statement.OperatingExpenses, -1));
        return statement;
    }

    /// <summary>
    /// مجموعة تكلفة المبيعات (CostOfSales): تحت 51 أو داخل مجموعة حساب تكلفة البضاعة المباعة. ومنشأة على الجرد الدوري (حالياً أو سابقاً):
    /// حسابات المشتريات ومردوداتها وأول المدة وآخرها المحددة تُعرض هنا أياً كان نوعها (آخر المدة لا يظهر إيراداً ولو اختير حساب إيراد قديماً).
    /// </summary>
    private async Task<Func<Account, bool>> CostOfSalesRuleAsync(Dictionary<string, Account> accounts, CancellationToken ct)
    {
        var settings = await PostingAccounts.SettingsAsync(_db, ct);
        string? ParentOf(string code) => accounts.TryGetValue(code, out var a) ? a.ParentCode : null;
        var group = CostOfSales.Group(settings, ParentOf);
        var periodic = settings.InventoryMethod == InventorySystem.Periodic || settings.PreviousInventoryMethod == InventorySystem.Periodic
            ? CostOfSales.PeriodicAccounts(settings) : new HashSet<string>();
        // أول المدة وآخرها للمواقع: في تكلفة المبيعات دائماً (لا يحددها نوع أبيها)
        periodic.UnionWith(await CostOfSales.SitePeriodicAccountsAsync(_db, ct));
        return a => periodic.Contains(a.Code) || CostOfSales.Contains(a.Code, a.Type, ParentOf, group, c => accounts.TryGetValue(c, out var x) ? x.StatementSection : null);
    }

    // ---------------- أداء مراكز التكلفة ----------------
    /// <summary>
    /// إيرادات كل مركز وتكاليفه وصافيه في الفترة من سطور حسابات الدخل وحدها (بلا قيود الإقفال كقائمة الدخل).
    /// ليس ميزان مراجعة: الطرف المقابل (الخزينة، الذمم، الضريبة) بلا مركز في الغالب، فلا يُعرض مدين المركز ودائنه متوازنين.
    /// المرشّح يشمل المركز وفروعه؛ وبلا مرشّح تظهر حركة حسابات الدخل غير الموزَّعة على مراكز منفصلة.
    /// </summary>
    public async Task<CostCenterPerformanceDto> GetCostCenterPerformanceAsync(DateTime from, DateTime to, Guid? costCenterId = null, string? module = null,
        CancellationToken ct = default)
    {
        EnsurePeriod(from, to);
        var centers = await CostCenterRules.ScopeAsync(_db, costCenterId, ct);
        var accounts = await AccountsAsync(ct);
        var isCostOfSales = await CostOfSalesRuleAsync(accounts, ct);
        var movements = await (from l in IncomeLines(@from.Date, to, excludeYearClosing: true, module, centers)
                               group l by new { l.CostCenterId, l.AccountCode } into g
                               select new { g.Key.CostCenterId, g.Key.AccountCode, Net = g.Sum(x => x.Debit - x.Credit) }).ToListAsync(ct);

        var report = new CostCenterPerformanceDto { From = from.Date, To = to.Date, CostCenterId = costCenterId };
        var rows = new Dictionary<Guid, CostCenterPerformanceRowDto>();
        foreach (var m in movements)
        {
            if (m.Net == 0 || !accounts.TryGetValue(m.AccountCode, out var account)
                || account.Type is not (AccountCategory.Revenue or AccountCategory.Expense)) continue;
            CostCenterPerformanceRowDto row;
            if (m.CostCenterId is not { } id) row = report.Unassigned ??= new CostCenterPerformanceRowDto();
            else if (!rows.TryGetValue(id, out row!)) rows[id] = row = new CostCenterPerformanceRowDto { CostCenterId = id };
            if (isCostOfSales(account)) row.CostOfSales += m.Net;
            else if (account.Type == AccountCategory.Revenue) row.Revenue -= m.Net;
            else row.OperatingExpenses += m.Net;
        }

        // المرشّح يُظهر المركز وفروعه ولو بلا حركة، فلا يُفهم غيابها على أنه خطأ
        if (centers != null) foreach (var id in centers) rows.TryAdd(id, new CostCenterPerformanceRowDto { CostCenterId = id });
        var ids = rows.Keys.ToList();
        var info = await _db.Set<CostCenter>().AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
        foreach (var (id, row) in rows)
            if (info.TryGetValue(id, out var c)) { row.Code = c.Code; row.NameAr = c.NameAr; row.NameEn = c.NameEn; row.ParentId = c.ParentId; row.IsActive = c.IsActive; }
        report.Rows = rows.Values.OrderBy(r => r.Code, StringComparer.Ordinal).ToList();
        foreach (var row in report.Rows.Append(report.Unassigned).OfType<CostCenterPerformanceRowDto>()) row.Round();
        report.TotalRevenue = report.Rows.Sum(r => r.Revenue);
        report.TotalCosts = report.Rows.Sum(r => r.CostOfSales + r.OperatingExpenses);
        report.NetResult = report.Rows.Sum(r => r.NetResult);
        return report;
    }

    // ---------------- قائمة المركز المالي ----------------
    public async Task<FinancialPositionDto> GetFinancialPositionAsync(DateTime? asOf, DateTime? compareAsOf, string? module = null, CancellationToken ct = default)
    {
        var date = (asOf ?? SaudiTime.Today).Date;
        var accounts = await AccountsAsync(ct);
        var current = await NetByAccountAsync(null, date, excludeYearClosing: false, module, ct);
        var previous = compareAsOf.HasValue ? await NetByAccountAsync(null, compareAsOf.Value, excludeYearClosing: false, module, ct) : null;
        // التصنيف المستقل عن الرمز (الصريح أو الموروث من الأب)
        var sections = AccountSections.Resolve(accounts.Values);
        bool IsNonCurrent(Account a) => sections[a.Id] == AccountStatementSection.NonCurrentAsset;

        var position = new FinancialPositionDto
        {
            AsOf = date, CompareAsOf = compareAsOf?.Date,
            CurrentAssets = Section(accounts, current, previous, a => a.Type == AccountCategory.Asset && !IsNonCurrent(a), 1),
            NonCurrentAssets = Section(accounts, current, previous, a => a.Type == AccountCategory.Asset && IsNonCurrent(a), 1),
            Liabilities = Section(accounts, current, previous, a => a.Type == AccountCategory.Liability, -1),
            Equity = Section(accounts, current, previous, a => a.Type == AccountCategory.Equity, -1),
        };
        // الإيرادات والمصروفات غير المقفلة: نتيجة تُضاف لحقوق الملكية حتى يُقفلها قيد إقفال السنة
        var unclosed = Section(accounts, current, previous, a => a.Type is AccountCategory.Revenue or AccountCategory.Expense, -1);
        position.UnclosedProfit = new StatementSectionDto { Total = unclosed.Total, Comparative = unclosed.Comparative };
        position.TotalAssets = Total((position.CurrentAssets, 1), (position.NonCurrentAssets, 1));
        position.TotalLiabilitiesAndEquity = Total((position.Liabilities, 1), (position.Equity, 1), (position.UnclosedProfit, 1));
        position.IsBalanced = Math.Abs(position.TotalAssets.Total - position.TotalLiabilitiesAndEquity.Total) < 0.01m;
        // الجرد الدوري: قيود قديمة نقلت أصل المخزون إلى بضاعة أول المدة ولم تُعالج بعد (رصيد المخزون أقل من حقيقته)
        position.Warnings = await PeriodicLegacyRemediation.WarningsAsync(_db, ct);
        return position;
    }

    // ---------------- قائمة التدفقات النقدية ----------------
    public async Task<CashFlowDto> GetCashFlowAsync(DateTime from, DateTime to, DateTime? compareFrom, DateTime? compareTo, string? module = null, CancellationToken ct = default)
    {
        EnsurePeriod(from, to);
        var compare = compareFrom.HasValue && compareTo.HasValue;
        if (compare) EnsurePeriod(compareFrom!.Value, compareTo!.Value);

        var accounts = await AccountsAsync(ct);
        var current = await CashCounterpartsAsync(from.Date, to, module, ct);
        var previous = compare ? await CashCounterpartsAsync(compareFrom!.Value.Date, compareTo!.Value, module, ct) : null;

        // الاستثمار: الأصول غير المتداولة؛ التمويل: حقوق الملكية والالتزامات غير المتداولة (بالتصنيف لا بالرمز)
        var sections = AccountSections.Resolve(accounts.Values);
        bool IsInvesting(Account a) => sections[a.Id] == AccountStatementSection.NonCurrentAsset;
        bool IsFinancing(Account a) => a.Type == AccountCategory.Equity || sections[a.Id] == AccountStatementSection.NonCurrentLiability;

        var flow = new CashFlowDto
        {
            From = from.Date, To = to.Date, CompareFrom = compare ? compareFrom!.Value.Date : null, CompareTo = compare ? compareTo!.Value.Date : null,
            // الحساب المقابل الدائن مصدر نقد (+) والمدين استخدام له (−)
            Operating = Section(accounts, current, previous, a => !IsInvesting(a) && !IsFinancing(a), -1),
            Investing = Section(accounts, current, previous, IsInvesting, -1),
            Financing = Section(accounts, current, previous, IsFinancing, -1),
            OpeningCash = new StatementSectionDto
            {
                Total = await CashBalanceAsync(from.Date.AddDays(-1), module, ct),
                Comparative = compare ? await CashBalanceAsync(compareFrom!.Value.Date.AddDays(-1), module, ct) : 0,
            },
        };
        flow.NetChange = Total((flow.Operating, 1), (flow.Investing, 1), (flow.Financing, 1));
        flow.ClosingCash = Total((flow.OpeningCash, 1), (flow.NetChange, 1));
        return flow;
    }

    /// <summary>
    /// السطور غير النقدية في القيود التي حرّكت النقدية خلال الفترة: مجموع (دائن − مدين) لها يساوي صافي حركة النقد
    /// في القيد نفسه (القيد متوازن)، فتُنسب كل حركة نقد إلى حسابها المقابل بدقة.
    /// </summary>
    private async Task<List<Movement>> CashCounterpartsAsync(DateTime from, DateTime to, string? module, CancellationToken ct)
    {
        var end = to.Date.AddDays(1);
        var moduleScope = ReportModuleScope.Normalize(module);
        var lines = LedgerLines.Current(_db);
        // النقدية بسلسلة الآباء (الصناديق والبنوك وفروعهما)، لا ببداية الرمز
        var cash = (await TreasuryAccounts.LoadAsync(_db, ct)).CashCodes();
        var cashEntryIds = from l in lines
                           join e in ReportModuleScope.Entries(_db.Set<JournalEntry>().AsNoTracking(), moduleScope) on l.JournalEntryId equals e.Id
                           where e.Date >= @from && e.Date < end && cash.Contains(l.AccountCode)
                           select e.Id;
        var counterparts = await lines.Where(l => cashEntryIds.Contains(l.JournalEntryId) && !cash.Contains(l.AccountCode))
            .GroupBy(l => l.AccountCode).Select(g => new { Code = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).ToListAsync(ct);
        return counterparts.Select(c => new Movement(c.Code, c.Debit - c.Credit)).ToList();
    }

    private async Task<decimal> CashBalanceAsync(DateTime asOf, string? module, CancellationToken ct)
    {
        var treasury = await TreasuryAccounts.LoadAsync(_db, ct);
        return DocumentPricing.Round((await NetByAccountAsync(null, asOf, excludeYearClosing: false, module, ct)).Where(m => treasury.IsCash(m.Code)).Sum(m => m.Net));
    }
}
