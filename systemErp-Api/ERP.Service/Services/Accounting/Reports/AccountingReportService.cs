using Zomp.EFCore.WindowFunctions;
using ERP.Service.Services.Shared;
using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;

using DevExtreme.AspNet.Data.ResponseModel;

namespace ERP.Service.Services.Accounting;

public class AccountingReportService : IAccountingReportService
{
    private readonly ErpDbContext _db;
    public AccountingReportService(ErpDbContext db) => _db = db;

    /// <summary>سطور القيود برمز الحساب الحالي (الربط بالمعرّف؛ رمز السطر لقطة تاريخية).</summary>
    private IQueryable<JournalEntryLine> Lines => LedgerLines.Current(_db);
    /// <summary>قيود الإهلاك تجمع أصول عدة مواقع في قيد واحد، فلا تُنسب لموقع القيد (كقائمة الدخل).</summary>
    private const string DepreciationSource = "fixed_asset_depreciation";
    private IQueryable<JournalEntry> Entries => _db.Set<JournalEntry>().AsNoTracking();
    private IQueryable<Account> Accounts => _db.Set<Account>().AsNoTracking();

    /// <summary>ميزان المراجعة: صف لكل حساب تحرّك حتى نهاية الفترة، مجمَّعاً في قاعدة البيانات.</summary>
    /// <remarks>مع موقع: قيود الموقع وحدها (بموقع القيد، بلا قيود الإهلاك الموزعة على عدة مواقع).</remarks>
    private IQueryable<TrialBalanceItemDto> TrialBalanceQuery(DateTime? from, DateTime? to, string? module, Guid? warehouseId = null)
    {
        // القيود تحمل وقت المستند: الفترة بالأيام، فنهايتها قبل بداية اليوم التالي
        DateTime? start = from?.Date, end = to?.Date.AddDays(1);
        var moduleScope = ReportModuleScope.Normalize(module);
        var hasStart = start.HasValue;
        var lines = from l in Lines
                    join e in ReportModuleScope.Entries(Entries, moduleScope) on l.JournalEntryId equals e.Id
                    where e.Status != JournalEntryStatus.Draft // المسودة لا تدخل الأرصدة (ككشف الحساب والقوائم المالية)
                          && (warehouseId == null || (e.WarehouseId == warehouseId && e.SourceType != DepreciationSource))
                    select new { l.AccountCode, l.Debit, l.Credit, e.Date };
        if (end.HasValue) lines = lines.Where(l => l.Date < end);

        var totals = from l in lines
                     group l by l.AccountCode into g
                     select new
                     {
                         Code = g.Key,
                         OpenNet = g.Sum(x => hasStart && x.Date < start ? x.Debit - x.Credit : 0m),
                         PeriodDebit = g.Sum(x => !hasStart || x.Date >= start ? x.Debit : 0m),
                         PeriodCredit = g.Sum(x => !hasStart || x.Date >= start ? x.Credit : 0m),
                     };
        return from t in totals
               join a in Accounts on t.Code equals a.Code into matched
               from a in matched.DefaultIfEmpty()
               select new { t, a, CloseNet = t.OpenNet + t.PeriodDebit - t.PeriodCredit } into r
               select new TrialBalanceItemDto
               {
                   AccountCode = r.t.Code, AccountNameAr = r.a.NameAr ?? r.t.Code, AccountCategory = (AccountCategory?)r.a.Type ?? AccountCategory.Asset,
                   OpeningDebit = r.t.OpenNet > 0 ? r.t.OpenNet : 0m, OpeningCredit = r.t.OpenNet < 0 ? -r.t.OpenNet : 0m,
                   PeriodDebit = r.t.PeriodDebit, PeriodCredit = r.t.PeriodCredit,
                   ClosingDebit = r.CloseNet > 0 ? r.CloseNet : 0m, ClosingCredit = r.CloseNet < 0 ? -r.CloseNet : 0m,
               };
    }

    private sealed class LedgerLine
    {
        public Guid Id { get; set; }
        public Guid EntryId { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public DateTime Date { get; set; }
        /// <summary>يوم القيد بلا وقت: مستندات تحمل وقتها وأخرى (السندات) تُؤرَّخ بأول اليوم، فلا يصلح الوقت لترتيب حركات اليوم.</summary>
        public DateTime Day { get; set; }
        /// <summary>وقت تسجيل القيد: ترتيب حركات اليوم الواحد كما سُجّلت فعلاً.</summary>
        public DateTime RecordedAt { get; set; }
        public string EntryNumber { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ReferenceNumber { get; set; }
        public string? ReferenceType { get; set; }
        public string? Notes { get; set; }
        public Guid? CostCenterId { get; set; }
        public string? CostCenterCode { get; set; }
    }

    private IQueryable<CostCenter> CostCenters => _db.Set<CostCenter>().AsNoTracking();

    /// <summary>
    /// حركات الحساب؛ مرشّح المراكز (المركز وفروعه) يجعل الكشف كشفَ الحساب في المركز، برصيده الافتتاحي والجاري فيه.
    /// المسودة لا تدخل الكشف، والقيد المعكوس يبقى مع قيد عكسه (صافيهما صفر) كما في الأرصدة المرحّلة.
    /// </summary>
    /// <summary>أسطر الحساب؛ مرشّح الموقع بموقع القيد (كقائمة الدخل: قيود الإهلاك الموزعة على عدة مواقع خارجه).</summary>
    private IQueryable<LedgerLine> AccountLines(string accountCode, string? module, List<Guid>? costCenters, Guid? warehouseId = null)
    {
        var moduleScope = ReportModuleScope.Normalize(module);
        return from l in Lines
               join e in ReportModuleScope.Entries(Entries, moduleScope) on l.JournalEntryId equals e.Id
               where l.AccountCode == accountCode && e.Status != JournalEntryStatus.Draft
                     && (costCenters == null || (l.CostCenterId != null && costCenters.Contains(l.CostCenterId.Value)))
                     && (warehouseId == null || (e.WarehouseId == warehouseId && e.SourceType != DepreciationSource))
               select new LedgerLine
               {
                   Id = l.Id, EntryId = e.Id, Debit = l.Debit, Credit = l.Credit, Date = e.Date, Day = e.Date.Date, RecordedAt = e.CreatedAt, EntryNumber = e.EntryNumber,
                   Description = e.Description, ReferenceNumber = e.ReferenceNumber, ReferenceType = e.ReferenceType, Notes = l.Notes, CostCenterId = l.CostCenterId,
                   CostCenterCode = CostCenters.Where(c => c.Id == l.CostCenterId).Select(c => c.Code).FirstOrDefault(),
               };
    }

    /// <summary>الفترة بالأيام شاملةً يومَي البداية والنهاية كاملين (القيود تحمل وقت المستند).</summary>
    private static IQueryable<LedgerLine> InPeriod(IQueryable<LedgerLine> lines, DateTime? from, DateTime? to)
    {
        if (from.HasValue) { var start = from.Value.Date; lines = lines.Where(x => x.Date >= start); }
        if (to.HasValue) { var end = to.Value.Date.AddDays(1); lines = lines.Where(x => x.Date < end); }
        return lines;
    }

    private async Task<Account> AccountAsync(string accountCode, CancellationToken ct)
        => await Accounts.FirstOrDefaultAsync(a => a.Code == accountCode, ct) ?? throw new NotFoundException(Messages.AccountNotFound);

    /// <summary>
    /// حركات الحساب في الفترة، والرصيد الجاري لكل حركة يُحسب في قاعدة البيانات: مجموع كل ما سبقها (ومنه ما قبل الفترة)
    /// بترتيب الكشف الموحّد (<see cref="RunningBalances"/>)، و<see cref="AccountLedgerEntryDto.Sequence"/> موضعها فيه.
    /// </summary>
    private IQueryable<AccountLedgerEntryDto> StatementEntries(Account account, DateTime? from, DateTime? to, string? module, List<Guid>? costCenters, decimal rate,
        Guid? warehouseId = null)
    {
        var all = AccountLines(account.Code, module, costCenters, warehouseId);
        return from x in InPeriod(all, @from, to)
               join w in RunningBalances(account, module, costCenters, warehouseId) on x.Id equals w.LineId
               select new AccountLedgerEntryDto
               {
                   Id = x.Id, EntryId = x.EntryId, Date = x.Date, EntryNumber = x.EntryNumber, Description = string.IsNullOrWhiteSpace(x.Notes) ? x.Description : x.Notes!,
                   Debit = x.Debit, Credit = x.Credit, ReferenceNumber = x.ReferenceNumber, CostCenterId = x.CostCenterId, CostCenterCode = x.CostCenterCode,
                   ReferenceType = x.ReferenceType ?? "manual", DocumentNumber = x.ReferenceNumber ?? x.EntryNumber,
                   RunningBalance = w.Running, RunningBalanceInAccountCurrency = w.Running / rate, Sequence = w.Sequence,
               };
    }

    private sealed class RunningRow
    {
        public Guid LineId { get; set; }
        public decimal Running { get; set; }
        public long Sequence { get; set; }
    }

    /// <summary>
    /// الرصيد الجاري لكل سطر من أسطر الحساب بدالة نافذة (SUM() OVER) تمرّ على الأسطر مرة واحدة، بدل جمع كل ما سبق السطر لكل سطر على حدة.
    /// ترتيب الكشف الموحّد (هنا فقط، والفرز الافتراضي يتبعه عبر Sequence): يوم القيد ← وقت تسجيله ← رقمه ← السطر. لا يُرتَّب بوقت التاريخ:
    /// الفاتورة تحمل وقتها والسند يُؤرَّخ بأول اليوم، فكان سند مسجَّل بعد فاتورة يسبقها ويُظهر رصيداً وسيطاً لم يحدث.
    /// تُحسب على أسطر <see cref="AccountLines"/> نفسها (المنشأة والوحدة ومراكز التكلفة) فتشمل ما قبل الفترة، ثم تُربط بأسطر الفترة:
    /// يبقى الرصيد صحيحاً مع الترقيم والفرز والفلترة والبحث.
    /// EF.Functions.Sum/RowNumber/Over من Zomp.EFCore.WindowFunctions (مسجّلة بـ UseWindowFunctions في إعداد SQL Server). الإطار ROWS لا RANGE
    /// الافتراضي: RANGE يرفض مفتاح ترتيب يتجاوز 900 بايت (رقم القيد نص طويل)، والترتيب فريد بالسطر فالنتيجة واحدة.
    /// </summary>
    private IQueryable<RunningRow> RunningBalances(Account account, string? module, List<Guid>? costCenters, Guid? warehouseId = null)
    {
        var sign = account.IsDebitNature ? 1m : -1m;
        return AccountLines(account.Code, module, costCenters, warehouseId).Select(x => new RunningRow
        {
            LineId = x.Id,
            Running = EF.Functions.Sum(sign * (x.Debit - x.Credit),
                EF.Functions.Over().OrderBy(x.Day).ThenBy(x.RecordedAt).ThenBy(x.EntryNumber).ThenBy(x.Id).Rows().FromUnbounded().ToCurrentRow()) ?? 0m,
            Sequence = EF.Functions.RowNumber(EF.Functions.Over().OrderBy(x.Day).ThenBy(x.RecordedAt).ThenBy(x.EntryNumber).ThenBy(x.Id)),
        });
    }

    /// <summary>
    /// فرز الكشف: الافتراضي ترتيب الكشف (Sequence)، والفرز بالتاريخ يعني اليوم ثم ترتيب التسجيل، وهو Sequence نفسه لأنه يبدأ باليوم؛
    /// فلا يسبق سندٌ مؤرَّخ بأول اليوم فاتورةً سُجّلت قبله. الفلترة بالتاريخ تبقى على التاريخ نفسه.
    /// </summary>
    private static void StatementSort(DataSourceLoadOptions options)
    {
        if (options.Sort == null) return;
        foreach (var s in options.Sort)
            if (string.Equals(s.Selector, nameof(AccountLedgerEntryDto.Date), StringComparison.OrdinalIgnoreCase))
                s.Selector = nameof(AccountLedgerEntryDto.Sequence);
    }

    /// <summary>عملة الحساب وسعر صرفها الحالي (العملة الأساسية بسعر 1 إن لم تُحدَّد للحساب أو لم توجد).</summary>
    private async Task<(string Code, decimal Rate)> AccountCurrencyAsync(Account account, CancellationToken ct)
    {
        var currencies = _db.Set<Currency>().AsNoTracking();
        var baseCode = await currencies.Where(c => c.IsBaseCurrency).Select(c => c.Code).FirstOrDefaultAsync(ct) ?? "SAR";
        var code = string.IsNullOrWhiteSpace(account.Currency) ? baseCode : account.Currency.Trim().ToUpperInvariant();
        if (code == baseCode) return (code, 1m);
        var rate = await currencies.Where(c => c.Code == code).Select(c => (decimal?)c.ExchangeRate).FirstOrDefaultAsync(ct);
        return rate is > 0 ? (code, rate.Value) : (baseCode, 1m);
    }

    public async Task<AccountStatementDto> GetAccountStatementAsync(string accountCode, DateTime? from, DateTime? to, string? module = null,
        Guid? costCenterId = null, bool includeEntries = true, Guid? warehouseId = null, CancellationToken ct = default)
    {
        if (warehouseId is { } site) _db.EnsureWarehouseAllowed(site);
        var account = await AccountAsync(accountCode, ct);
        var debitNature = account.IsDebitNature;
        var (currency, rate) = await AccountCurrencyAsync(account, ct);
        var centers = await CostCenterRules.ScopeAsync(_db, costCenterId, ct);
        var all = AccountLines(account.Code, module, centers, warehouseId);
        var start = from?.Date;
        var opening = start.HasValue ? await all.Where(x => x.Date < start).SumAsync(x => debitNature ? x.Debit - x.Credit : x.Credit - x.Debit, ct) : 0m;
        var period = await InPeriod(all, from, to).GroupBy(x => 1)
            .Select(g => new { Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).FirstOrDefaultAsync(ct);
        decimal debit = period?.Debit ?? 0m, credit = period?.Credit ?? 0m;
        var closing = opening + (debitNature ? debit - credit : credit - debit);
        return new AccountStatementDto
        {
            AccountCode = account.Code, AccountNameAr = account.NameAr, AccountNameEn = account.NameEn, IsDebitNature = debitNature,
            Currency = currency, ExchangeRate = rate, OpeningBalance = opening, PeriodDebit = debit, PeriodCredit = credit,
            ClosingBalance = closing, ClosingBalanceInAccountCurrency = closing / rate, CostCenterId = costCenterId,
            Entries = includeEntries
                ? await StatementEntries(account, from, to, module, centers, rate, warehouseId).OrderBy(x => x.Sequence).ToListAsync(ct)
                : new(),
        };
    }

    /// <summary>الحسابات الطرفية (لا أبناء لها): أرصدتها وحدها تُجمع حتى لا يُحسب الرصيد مرتين.</summary>
    /// <summary>حسابات الحركة: لا أبناء لها في الشجرة الفعلية (ParentAccountId).</summary>
    private IQueryable<Account> Leaves() => Accounts.Where(a => !Accounts.Any(c => c.ParentAccountId == a.Id));

    public async Task<FinancialSummaryDto> GetFinancialSummaryAsync(CancellationToken ct = default)
    {
        var byType = await Leaves().GroupBy(a => a.Type).Select(g => new { Type = g.Key, Balance = g.Sum(a => a.Balance) }).ToListAsync(ct);
        decimal Sum(AccountCategory t) => byType.Where(a => a.Type == t).Sum(a => a.Balance);
        var assets = Sum(AccountCategory.Asset); var liab = Sum(AccountCategory.Liability); var eq = Sum(AccountCategory.Equity);
        var rev = Sum(AccountCategory.Revenue); var exp = Sum(AccountCategory.Expense);
        var net = rev - exp;
        return new FinancialSummaryDto
        {
            TotalAssets = assets, TotalLiabilities = liab, TotalEquity = eq, TotalRevenues = rev, TotalExpenses = exp,
            NetProfitOrLoss = net, IsBalanceSheetBalanced = Math.Abs(assets - (liab + eq + net)) < 0.01m,
        };
    }

    public async Task<FinancialStatsDto> GetFinancialStatsAsync(CancellationToken ct = default)
    {
        var invoices = await _db.Set<InvoiceBase>().AsNoTracking().Where(i => i.Status == "posted").GroupBy(i => i.Kind)
            .Select(g => new { Kind = g.Key, Subtotal = g.Sum(i => i.Subtotal * i.ExchangeRate), Cost = g.Sum(i => i.TotalCost) }).ToListAsync(ct); // بالعملة الأساسية
        decimal Subtotal(InvoiceKind kind) => invoices.Where(i => i.Kind == kind).Sum(i => i.Subtotal);
        decimal Cost(InvoiceKind kind) => invoices.Where(i => i.Kind == kind).Sum(i => i.Cost);
        var sales = Subtotal(InvoiceKind.Sales) - Subtotal(InvoiceKind.SalesReturn);
        var purchases = Subtotal(InvoiceKind.Purchase) - Subtotal(InvoiceKind.PurchaseReturn);
        var cogs = Cost(InvoiceKind.Sales) - Cost(InvoiceKind.SalesReturn);

        var vouchers = await _db.Set<Voucher>().AsNoTracking().GroupBy(v => v.Type).Select(g => new { g.Key, Sum = g.Sum(v => v.Amount) }).ToListAsync(ct);
        var posting = await PostingAccounts.SettingsAsync(_db, ct);
        string outputVatCode = posting.OutputVat(), inputVatCode = posting.InputVat();
        // النقدية بسلسلة الآباء (الصناديق والبنوك وفروعهما)، لا ببداية الرمز
        var cash = (await TreasuryAccounts.LoadAsync(_db, ct)).CashCodes();
        // التصنيف والانتماء بالشجرة الفعلية والتصنيف المستقل، لا ببداية الرمز (docs/accountid-migration، المرحلة 5)
        var chart = await Accounts.ToListAsync(ct);
        var sections = AccountSections.Resolve(chart);
        var byId = chart.ToDictionary(a => a.Id);
        var byCode = chart.ToDictionary(a => a.Code);
        var parentIds = chart.Where(a => a.ParentAccountId != null).Select(a => a.ParentAccountId!.Value).ToHashSet();
        Guid? IdOf(string code) => byCode.TryGetValue(code, out var a) ? a.Id : null;
        bool Within(Account a, Guid? root)
        {
            var seen = new HashSet<Guid>();
            for (var c = a; root != null && c != null && seen.Add(c.Id); c = c.ParentAccountId is { } p ? byId.GetValueOrDefault(p) : null)
                if (c.Id == root) return true;
            return false;
        }
        Guid? outputVatId = IdOf(outputVatCode), inputVatId = IdOf(inputVatCode);
        Guid? receivablesId = IdOf(SystemAccounts.Code(_db, DefaultAccounts.Receivables)), payablesId = IdOf(SystemAccounts.Code(_db, DefaultAccounts.Payables));
        var leaves = chart.Where(a => !parentIds.Contains(a.Id)).ToList();
        var under = new
        {
            Opex = leaves.Where(a => sections[a.Id] == AccountStatementSection.OperatingExpense).Sum(a => a.Balance),
            OutputVat = leaves.Where(a => Within(a, outputVatId)).Sum(a => a.Balance),
            InputVat = leaves.Where(a => Within(a, inputVatId)).Sum(a => a.Balance),
            Banks = leaves.Where(a => cash.Contains(a.Code)).Sum(a => a.Balance), // الصناديق والبنوك
            Receivables = leaves.Where(a => Within(a, receivablesId)).Sum(a => a.Balance),
            Payables = leaves.Where(a => Within(a, payablesId)).Sum(a => a.Balance),
        };

        var opex = under.Opex;
        var outputVat = under.OutputVat; var inputVat = under.InputVat;
        var inventory = await _db.Set<Product>().AsNoTracking().SumAsync(p => p.CurrentStock * p.AverageCost, ct);

        return new FinancialStatsDto
        {
            TotalSales = sales, TotalPurchases = purchases,
            TotalReceipts = vouchers.FirstOrDefault(v => v.Key == VoucherType.Receipt)?.Sum ?? 0,
            TotalPayments = vouchers.FirstOrDefault(v => v.Key == VoucherType.Payment)?.Sum ?? 0,
            CogsTotal = cogs, OperatingExpenses = opex, NetProfit = sales - cogs - opex,
            InventoryValuation = inventory, OutputVat = outputVat, InputVat = inputVat, NetVatPayable = outputVat - inputVat,
            CashAndBankBalance = under?.Banks ?? 0, ReceivablesBalance = under?.Receivables ?? 0, PayablesBalance = under?.Payables ?? 0,
        };
    }

    public async Task<BalanceSheetDto> GetBalanceSheetAsync(DateTime? asOf, string? module = null, CancellationToken ct = default)
    {
        var date = (asOf ?? SaudiTime.Today).Date;
        var end = date.AddDays(1);
        var moduleScope = ReportModuleScope.Normalize(module);
        var movements = from l in Lines
                        join e in ReportModuleScope.Entries(Entries, moduleScope) on l.JournalEntryId equals e.Id
                        where e.Date < end && e.Status != JournalEntryStatus.Draft
                        group l by l.AccountCode into g
                        select new { Code = g.Key, Net = g.Sum(x => x.Debit) - g.Sum(x => x.Credit) };
        // صف لكل حساب له رصيد: هذا حجم القائمة نفسها
        var rows = await (from m in movements
                          join a in Accounts on m.Code equals a.Code
                          where m.Net != 0
                          orderby a.Code
                          select new { a.Code, a.NameAr, a.NameEn, a.Type, m.Net }).ToListAsync(ct);
        List<BalanceSheetLineDto> Section(AccountCategory type, int sign) => rows.Where(r => r.Type == type)
            .Select(r => new BalanceSheetLineDto { AccountCode = r.Code, NameAr = r.NameAr, NameEn = r.NameEn, Amount = sign * r.Net }).ToList();

        var sheet = new BalanceSheetDto
        {
            AsOf = date,
            Assets = Section(AccountCategory.Asset, 1), Liabilities = Section(AccountCategory.Liability, -1), Equity = Section(AccountCategory.Equity, -1),
            // إيراد دائن يزيد النتيجة ومصروف مدين ينقصها
            NetProfit = -rows.Where(r => r.Type is not (AccountCategory.Asset or AccountCategory.Liability or AccountCategory.Equity)).Sum(r => r.Net),
        };
        sheet.TotalAssets = sheet.Assets.Sum(l => l.Amount);
        sheet.TotalLiabilities = sheet.Liabilities.Sum(l => l.Amount);
        sheet.TotalEquity = sheet.Equity.Sum(l => l.Amount);
        sheet.TotalLiabilitiesAndEquity = sheet.TotalLiabilities + sheet.TotalEquity + sheet.NetProfit;
        sheet.IsBalanced = Math.Abs(sheet.TotalAssets - sheet.TotalLiabilitiesAndEquity) < 0.01m;
        return sheet;
    }

    /// <summary>
    /// ضريبة مدخلات مصاريف السيارات المرحّلة في الفترة (أسطر المصاريف الفعلية وسندات التكاليف الإضافية والمصروفات المدفوعة مقدماً):
    /// قيودها ليست فواتير ولا سندات فلا تلتقطها بقية الإقرار. السطر الملغى عُكس قيده فلا يدخل. ضريبة الاستيراد (المبلغ كله ضريبة)
    /// تدخل ضريبةً بلا وعاء هنا لأن وعاءها قيمة البضاعة في البيان الجمركي لا في السطر.
    /// </summary>
    private async Task<(decimal Net, decimal Vat)> CarChargesInputVatAsync(DateTime start, DateTime end, string[]? moduleScope, CancellationToken ct)
    {
        if (moduleScope != null && !moduleScope.Contains(PlatformModules.CarShowroom)) return (0, 0);
        var charges = await _db.Set<ERP.Core.Models.CarShowroom.AdditionalChargeLine>().AsNoTracking()
            .Where(l => l.Status == ERP.Core.Models.CarShowroom.ChargeStatus.Actual && l.JournalEntryId != null && l.IsVatRecoverable
                && l.Date >= start && l.Date < end && (l.VatAmount > 0 || l.IsInputTax))
            .Select(l => new { l.IsInputTax, l.BaseAmount, Vat = l.VatAmount * l.ExchangeRate }).ToListAsync(ct);
        var prepaid = await _db.Set<ERP.Core.Models.CarShowroom.PrepaidExpense>().AsNoTracking()
            .Where(e => e.Status != ERP.Core.Models.CarShowroom.PrepaidExpenseStatus.Cancelled && e.VatAmount > 0 && e.StartDate >= start && e.StartDate < end)
            .Select(e => new { e.TotalAmount, e.VatAmount }).ToListAsync(ct);
        var net = charges.Where(c => !c.IsInputTax).Sum(c => c.BaseAmount) + prepaid.Sum(e => e.TotalAmount);
        var vat = charges.Sum(c => c.IsInputTax ? c.BaseAmount : DocumentPricing.Round(c.Vat)) + prepaid.Sum(e => e.VatAmount);
        return (DocumentPricing.Round(net), DocumentPricing.Round(vat));
    }

    /// <summary>
    /// تسويات الضريبة بقيود يدوية في الفترة: ما قُيِّد يدوياً على حسابي ضريبة المخرجات والمدخلات.
    /// قيد سداد الضريبة للهيئة أو مقاصّتها ليس تسوية: يُعرف بأن سطوره الأخرى كلها نقدية/بنوك أو حسابات ضريبة، فيُستثنى.
    /// </summary>
    private async Task<(decimal Output, decimal Input)> ManualVatAdjustmentsAsync(DateTime start, DateTime end, string[]? moduleScope, CancellationToken ct)
    {
        var posting = await PostingAccounts.SettingsAsync(_db, ct);
        string outputVatCode = posting.OutputVat(), inputVatCode = posting.InputVat();
        var vatAccounts = new[] { outputVatCode, inputVatCode };
        // القيد اليدوي وعكسه (العكس يُلغي أثر التسوية في فترته)
        var manualEntryIds = from e in Entries
                             where e.Date >= start && e.Date < end
                                   && (moduleScope == null || moduleScope.Contains(e.Module))
                                   && (e.SourceType == null || e.SourceType == "manual"
                                       || (e.SourceType == "reversal" && Entries.Any(o => o.Id == e.SourceReferenceId && (o.SourceType == null || o.SourceType == "manual"))))
                             select e.Id;
        // يُستثنى القيد الذي لا طرف مقابل له غير النقدية/البنوك: سداد للهيئة/استرداد منها أو مقاصّة بين الحسابين
        var cash = (await TreasuryAccounts.LoadAsync(_db, ct)).CashCodes(); // بسلسلة الآباء لا ببداية الرمز
        var totals = await Lines
            .Where(l => vatAccounts.Contains(l.AccountCode) && manualEntryIds.Contains(l.JournalEntryId)
                && Lines.Any(o => o.JournalEntryId == l.JournalEntryId && !vatAccounts.Contains(o.AccountCode) && !cash.Contains(o.AccountCode)))
            .GroupBy(l => l.AccountCode).Select(g => new { Code = g.Key, Debit = g.Sum(l => l.Debit), Credit = g.Sum(l => l.Credit) }).ToListAsync(ct);
        var output = totals.Where(t => t.Code == outputVatCode).Sum(t => t.Credit - t.Debit);
        var input = totals.Where(t => t.Code == inputVatCode).Sum(t => t.Debit - t.Credit);
        return (DocumentPricing.Round(output), DocumentPricing.Round(input));
    }

    // ---------- توزيع مدفوعات المبيعات ----------

    /// <summary>
    /// فواتير المبيعات القياسية (جدول SalesInvoice في TPC؛ فواتير المعارض في جدول Invoice ولا تدخل هنا).
    /// القواعد موثّقة في <see cref="SalesPaymentBreakdownRowDto"/>.
    /// </summary>
    private async Task<IQueryable<SalesPaymentBreakdownRowDto>> SalesPaymentBreakdownQueryAsync(ReportQueryDto q, CancellationToken ct)
    {
        var customers = _db.Set<Customer>().AsNoTracking();
        var inv = _db.Set<SalesInvoice>().AsNoTracking();
        if (q.DateFrom.HasValue) inv = inv.Where(i => i.IssueDate >= q.DateFrom);
        if (q.EndExclusive() is { } end) inv = inv.Where(i => i.IssueDate < end);
        if (!string.IsNullOrWhiteSpace(q.PaymentMethodCode))
            inv = await WherePaidWithAsync(inv, q.PaymentMethodCode.Trim(), ct);

        return inv
            .Select(i => new
            {
                i,
                HasSplits = i.PaymentSplits.Any(),
                // بلا أسطر مجزأة: الفاتورة غير الآجلة والمعتمدة مدفوعة بكامل قيمتها بطريقتها
                Direct = i.PaymentMethod != PaymentMethod.Credit && i.Status != "draft" && i.Status != "cancelled" ? i.GrandTotal : 0m,
                Cust = customers.Where(c => c.Id == i.PartyId).Select(c => new { c.Phone, c.Email, c.City, c.VatNumber }).FirstOrDefault(),
            })
            .Select(x => new
            {
                x.i, x.Cust,
                Cash = x.HasSplits ? x.i.PaymentSplits.Where(s => s.Method == PaymentMethod.Cash).Sum(s => (decimal?)s.Amount) ?? 0 : (x.i.PaymentMethod == PaymentMethod.Cash ? x.Direct : 0),
                Card = x.HasSplits ? x.i.PaymentSplits.Where(s => s.Method == PaymentMethod.BankCard).Sum(s => (decimal?)s.Amount) ?? 0 : (x.i.PaymentMethod == PaymentMethod.BankCard ? x.Direct : 0),
                Transfer = x.HasSplits ? x.i.PaymentSplits.Where(s => s.Method == PaymentMethod.BankTransfer).Sum(s => (decimal?)s.Amount) ?? 0 : (x.i.PaymentMethod == PaymentMethod.BankTransfer ? x.Direct : 0),
                Credit = x.HasSplits ? x.i.PaymentSplits.Where(s => s.Method == PaymentMethod.Credit).Sum(s => (decimal?)s.Amount) ?? 0 : 0,
            })
            .Select(y => new SalesPaymentBreakdownRowDto
            {
                Id = y.i.Id, Number = y.i.InvoiceNumber, Date = y.i.IssueDate, Time = y.i.IssueTime, InvoiceStatus = y.i.Status,
                Customer = y.i.PartyName,
                Phone = y.i.PartyPhone != null && y.i.PartyPhone != "" ? y.i.PartyPhone : y.Cust!.Phone,
                Email = y.i.PartyEmail != null && y.i.PartyEmail != "" ? y.i.PartyEmail : y.Cust!.Email,
                Address = y.i.PartyAddress != null && y.i.PartyAddress != "" ? y.i.PartyAddress : y.Cust!.City,
                VatNumber = y.i.PartyVatNumber != null && y.i.PartyVatNumber != "" ? y.i.PartyVatNumber : y.Cust!.VatNumber,
                ItemQuantity = y.i.Items.Sum(it => (decimal?)it.Quantity) ?? 0,
                Subtotal = y.i.Subtotal, Discounts = y.i.DiscountTotal, Tax = y.i.VatTotal, Grand = y.i.GrandTotal,
                PaidCash = y.Cash, PaidBankCard = y.Card, PaidBankTransfer = y.Transfer, PaidCredit = y.Credit,
                Paid = y.Cash + y.Card + y.Transfer + y.Credit,
                Balance = y.i.GrandTotal - (y.Cash + y.Card + y.Transfer + y.Credit) > 0 ? y.i.GrandTotal - (y.Cash + y.Card + y.Transfer + y.Credit) : 0,
                PaymentStatus = y.i.GrandTotal - (y.Cash + y.Card + y.Transfer + y.Credit) <= 0 ? "paid"
                    : y.Cash + y.Card + y.Transfer + y.Credit > 0 ? "partial" : "unpaid",
            });
    }

    /// <summary>
    /// الفواتير المسدَّدة بطريقة الدفع المعرّفة <paramref name="code"/> (جدول طرق الدفع): سطر سداد مجزأ بمبلغ موجب برمزها،
    /// أو فاتورة بلا تجزئة طريقتها هذا الرمز. المستندات القديمة بلا رمز تُنسب—كما في الترحيل—لأول طريقة فعّالة من نوعها.
    /// </summary>
    private async Task<IQueryable<SalesInvoice>> WherePaidWithAsync(IQueryable<SalesInvoice> inv, string code, CancellationToken ct)
    {
        var methods = await _db.Set<PaymentMethodItem>().AsNoTracking().OrderBy(m => m.Code).ToListAsync(ct);
        var chosen = methods.FirstOrDefault(m => m.Code == code);
        if (chosen == null) return inv.Where(_ => false);

        var type = PaymentMethodRules.MethodOf(chosen.Type);
        var legacy = methods.FirstOrDefault(m => m.Status == "active" && PaymentMethodRules.MethodOf(m.Type) == type)?.Code == code;

        return inv.Where(i =>
            i.PaymentSplits.Any(s => s.Amount > 0 && (s.PaymentMethodCode == code
                || (legacy && (s.PaymentMethodCode == null || s.PaymentMethodCode == "") && s.Method == type)))
            || (!i.PaymentSplits.Any() && (i.PaymentMethodCode == code
                || (legacy && (i.PaymentMethodCode == null || i.PaymentMethodCode == "") && i.PaymentMethod == type))));
    }

    public async Task<LoadResult> LoadSalesPaymentBreakdownAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
        => await ReportLoader.LoadAsync(await SalesPaymentBreakdownQueryAsync(q, ct), options, nameof(SalesPaymentBreakdownRowDto.Id), ct,
            EntityLoader.Desc(nameof(SalesPaymentBreakdownRowDto.Date)), EntityLoader.Desc(nameof(SalesPaymentBreakdownRowDto.Time)),
            EntityLoader.Desc(nameof(SalesPaymentBreakdownRowDto.Number)));

    private IQueryable<VatDetailRowDto> VatDetailsQuery(ReportQueryDto q)
    {
        if (!q.DateFrom.HasValue && !q.DateTo.HasValue && string.IsNullOrWhiteSpace(q.DocumentNumber))
            throw new ValidationFailedException("حدد فترة أو رقم سند لعرض التقرير التفصيلي للضريبة.");
        if (q.DateFrom.HasValue && q.DateTo.HasValue && q.DateFrom.Value.Date > q.DateTo.Value.Date)
            throw new ValidationFailedException(Messages.PeriodEndBeforeStart);

        var inv = _db.Set<InvoiceBase>().AsNoTracking().Where(i => i.Status == "posted");
        if (q.DateFrom.HasValue) inv = inv.Where(i => i.IssueDate >= q.DateFrom.Value.Date);
        if (q.DateTo.HasValue) inv = inv.Where(i => i.IssueDate < q.EndExclusive());
        if (!string.IsNullOrWhiteSpace(q.DocumentNumber))
        {
            var number = q.DocumentNumber.Trim();
            inv = inv.Where(i => i.InvoiceNumber.Contains(number));
        }
        if (!string.IsNullOrWhiteSpace(q.DocumentKind))
        {
            var kindText = q.DocumentKind.Replace("_", string.Empty);
            if (!Enum.TryParse<InvoiceKind>(kindText, true, out var kind))
                throw new ValidationFailedException("نوع مستند الضريبة غير معروف.");
            inv = inv.Where(i => i.Kind == kind);
        }
        var moduleScope = ReportModuleScope.Normalize(q.Module);
        if (moduleScope != null) inv = inv.Where(i => moduleScope.Contains(i.Module));
        var items = from item in _db.Set<InvoiceItemBase>().AsNoTracking()
                    join invoice in inv on item.InvoiceId equals invoice.Id
                    select new
                    {
                        ItemId = item.Id,
                        Invoice = invoice,
                        item.VatCategory,
                        item.VatRate,
                        item.TotalBeforeVat,
                        item.VatAmount,
                        item.TotalAfterVat,
                        WarehouseId = item.WarehouseId ?? invoice.WarehouseId,
                        CostCenterId = item.CostCenterId ?? invoice.CostCenterId,
                    };
        var groups = from row in items
                     group row by new
                     {
                         row.ItemId,
                         row.Invoice.Id, row.Invoice.InvoiceNumber, row.Invoice.IssueDate, row.Invoice.Kind, row.Invoice.InvoiceType,
                         row.Invoice.IsReturn, row.Invoice.PartyName, row.Invoice.PartyVatNumber, row.Invoice.ExchangeRate,
                         row.Invoice.ReturnReason, row.Invoice.Notes, row.Invoice.AssignedToUserId, row.Invoice.CreatedByUserId,
                         row.VatCategory, row.VatRate, row.WarehouseId, row.CostCenterId,
                     } into grouped
                     select new
                     {
                         grouped.Key,
                         Net = grouped.Sum(x => x.TotalBeforeVat),
                         Vat = grouped.Sum(x => x.VatAmount),
                         Total = grouped.Sum(x => x.TotalAfterVat),
                     };
        var warehouses = _db.Set<Warehouse>().AsNoTracking();
        var centers = _db.Set<CostCenter>().AsNoTracking();
        var users = _db.Set<User>().AsNoTracking();
        return groups.Select(group => new VatDetailRowDto
        {
            Id = group.Key.ItemId,
            DocumentNumber = group.Key.InvoiceNumber,
            Date = group.Key.IssueDate,
            Kind = group.Key.Kind,
            InvoiceType = group.Key.InvoiceType,
            TaxType = group.Key.VatCategory,
            VatRate = group.Key.VatRate,
            Description = group.Key.ReturnReason ?? group.Key.Notes ?? string.Empty,
            DocumentAmount = (group.Key.IsReturn || group.Key.Kind == InvoiceKind.SalesReturn || group.Key.Kind == InvoiceKind.PurchaseReturn
                || group.Key.InvoiceType == InvoiceType.CreditNote ? -1m : 1m) * group.Net * (group.Key.ExchangeRate <= 0 ? 1m : group.Key.ExchangeRate),
            CollectedVat = group.Key.Kind == InvoiceKind.Sales || group.Key.Kind == InvoiceKind.SalesReturn
                ? (group.Key.IsReturn || group.Key.InvoiceType == InvoiceType.CreditNote ? -1m : 1m) * group.Vat * (group.Key.ExchangeRate <= 0 ? 1m : group.Key.ExchangeRate)
                : 0m,
            PaidVat = group.Key.Kind == InvoiceKind.Purchase || group.Key.Kind == InvoiceKind.PurchaseReturn
                ? (group.Key.IsReturn || group.Key.InvoiceType == InvoiceType.CreditNote ? -1m : 1m) * group.Vat * (group.Key.ExchangeRate <= 0 ? 1m : group.Key.ExchangeRate)
                : 0m,
            TotalIncludingVat = (group.Key.IsReturn || group.Key.Kind == InvoiceKind.SalesReturn || group.Key.Kind == InvoiceKind.PurchaseReturn
                || group.Key.InvoiceType == InvoiceType.CreditNote ? -1m : 1m) * group.Total * (group.Key.ExchangeRate <= 0 ? 1m : group.Key.ExchangeRate),
            WarehouseNameAr = warehouses.Where(w => w.Id == group.Key.WarehouseId).Select(w => w.NameAr).FirstOrDefault(),
            WarehouseNameEn = warehouses.Where(w => w.Id == group.Key.WarehouseId).Select(w => w.NameEn).FirstOrDefault(),
            UserName = users.Where(u => u.Id == (group.Key.AssignedToUserId ?? group.Key.CreatedByUserId)).Select(u => u.Name).FirstOrDefault(),
            PartyName = group.Key.PartyName,
            VatNumber = group.Key.PartyVatNumber,
            CostCenterNameAr = centers.Where(c => c.Id == group.Key.CostCenterId).Select(c => c.NameAr).FirstOrDefault(),
            CostCenterNameEn = centers.Where(c => c.Id == group.Key.CostCenterId).Select(c => c.NameEn).FirstOrDefault(),
        });
    }

    public Task<LoadResult> LoadVatDetailsAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
        => ReportLoader.LoadAsync(VatDetailsQuery(q), options, nameof(VatDetailRowDto.Id), ct,
            EntityLoader.Desc(nameof(VatDetailRowDto.Date)), EntityLoader.Desc(nameof(VatDetailRowDto.DocumentNumber)));

    public async Task<VatReturnDto> GetVatReturnAsync(DateTime from, DateTime to, string? module = null, CancellationToken ct = default)
    {
        if (to < from) throw new ValidationFailedException(Messages.PeriodEndBeforeStart);
        // من سطور الفواتير المرحّلة في الفترة: كل سطر بتصنيفه الضريبي، محوَّلاً للعملة الأساسية، والمرتجعات تُطرح.
        // التجميع في قاعدة البيانات يحفظ جهة المستند ونوعه لتفصيل المرتجعات والإشعارات في النموذج.
        var start = from.Date; var end = to.Date.AddDays(1);
        var moduleScope = ReportModuleScope.Normalize(module);
        var exportCodes = VatExemptionReasons.ExportCodes;
        var lines = await (from item in _db.Set<InvoiceItemBase>().AsNoTracking()
                           join i in _db.Set<InvoiceBase>().AsNoTracking() on item.InvoiceId equals i.Id
                           where i.Status == "posted" && i.IssueDate >= start && i.IssueDate < end
                                 && (moduleScope == null || moduleScope.Contains(i.Module))
                           select new
                           {
                               Sales = i.Kind == InvoiceKind.Sales || i.Kind == InvoiceKind.SalesReturn,
                               Return = i.Kind == InvoiceKind.SalesReturn || i.Kind == InvoiceKind.PurchaseReturn,
                               i.InvoiceType,
                               item.VatCategory, Export = exportCodes.Contains(item.VatExemptionReasonCode),
                               Net = item.TotalBeforeVat * (i.ExchangeRate <= 0 ? 1 : i.ExchangeRate),
                               Vat = item.VatAmount * (i.ExchangeRate <= 0 ? 1 : i.ExchangeRate),
                           } into l
                           group l by new { l.Sales, l.Return, l.InvoiceType, l.VatCategory, l.Export } into g
                           select new
                           {
                               g.Key.Sales, g.Key.Return, g.Key.InvoiceType, g.Key.VatCategory, g.Key.Export,
                               Net = g.Sum(l => l.Net), Vat = g.Sum(l => l.Vat),
                           }).ToListAsync(ct);

        // exports: null = لا تمييز، true = الصادرات فقط، false = ما عداها
        decimal Sum(bool sales, VatCategory? category, bool vat, bool? exports = null)
            => DocumentPricing.Round(lines
                .Where(l => l.Sales == sales && (!category.HasValue || l.VatCategory == category) && (!exports.HasValue || l.Export == exports))
                .Sum(l => vat ? (l.Return ? -l.Vat : l.Vat) : (l.Return ? -l.Net : l.Net)));

        // مصروفات وإيرادات مباشرة بضريبة مسجَّلة بسندات صرف/قبض (خاضعة للنسبة الأساسية)
        var vouchers = await _db.Set<Voucher>().AsNoTracking().Where(v => v.VatAmount > 0 && v.Date >= start && v.Date < end
                && (moduleScope == null || moduleScope.Contains(v.Module)))
            .GroupBy(v => v.Type).Select(g => new { Type = g.Key, Net = g.Sum(v => v.Amount - v.VatAmount), Vat = g.Sum(v => v.VatAmount) }).ToListAsync(ct);
        decimal VoucherNet(VoucherType type) => vouchers.Where(v => v.Type == type).Sum(v => v.Net);
        decimal VoucherVat(VoucherType type) => vouchers.Where(v => v.Type == type).Sum(v => v.Vat);

        var manualEntryIds = from e in Entries
                             where e.Date >= start && e.Date < end
                                   && e.Status == JournalEntryStatus.Posted
                                   && (moduleScope == null || moduleScope.Contains(e.Module))
                                   && (e.SourceType == null || e.SourceType == "manual"
                                       || (e.SourceType == "reversal" && Entries.Any(o => o.Id == e.SourceReferenceId && (o.SourceType == null || o.SourceType == "manual"))))
                             select e.Id;
        var journalAmounts = await (from line in Lines
                                    join entryId in manualEntryIds on line.JournalEntryId equals entryId
                                    join account in Accounts on line.AccountCode equals account.Code
                                    where account.Type == AccountCategory.Revenue || account.Type == AccountCategory.Expense
                                    group line by account.Type into grouped
                                    select new
                                    {
                                        Type = grouped.Key,
                                        Debit = grouped.Sum(line => line.Debit),
                                        Credit = grouped.Sum(line => line.Credit),
                                    }).ToListAsync(ct);
        decimal JournalNet(AccountCategory type) => DocumentPricing.Round(journalAmounts
            .Where(amount => amount.Type == type)
            .Sum(amount => type == AccountCategory.Revenue ? amount.Credit - amount.Debit : amount.Debit - amount.Credit));

        VatReturnModelLineDto BuildModelLine(string key, bool sales, VatCategory category)
        {
            var categoryLines = lines.Where(line => line.Sales == sales
                && (line.VatCategory == category || (category == VatCategory.Standard && line.VatCategory == VatCategory.MarginScheme)));
            return new VatReturnModelLineDto
            {
                RowKey = key,
                NetAmountAfterReturns = DocumentPricing.Round(categoryLines
                    .Where(line => !line.Return && line.InvoiceType is not (InvoiceType.CreditNote or InvoiceType.DebitNote))
                    .Sum(line => line.Net)
                    - categoryLines.Where(line => line.Return).Sum(line => line.Net)),
                Returns = DocumentPricing.Round(categoryLines.Where(line => line.Return).Sum(line => line.Net)),
                CreditNoteAmounts = DocumentPricing.Round(categoryLines
                    .Where(line => !line.Return && line.InvoiceType == InvoiceType.CreditNote).Sum(line => line.Net)),
                DebitNoteAmounts = DocumentPricing.Round(categoryLines
                    .Where(line => !line.Return && line.InvoiceType == InvoiceType.DebitNote).Sum(line => line.Net)),
            };
        }

        var salesStandard = BuildModelLine("salesStandard", true, VatCategory.Standard);
        var salesExempt = BuildModelLine("salesExempt", true, VatCategory.Exempt);
        var salesZero = BuildModelLine("salesZero", true, VatCategory.ZeroRated);
        salesStandard.RevenueVouchers = DocumentPricing.Round(VoucherNet(VoucherType.Receipt));
        salesStandard.RevenueJournalEntries = JournalNet(AccountCategory.Revenue);
        var purchasesStandard = BuildModelLine("purchasesStandard", false, VatCategory.Standard);
        var purchasesExempt = BuildModelLine("purchasesExempt", false, VatCategory.Exempt);
        var purchasesZero = BuildModelLine("purchasesZero", false, VatCategory.ZeroRated);
        purchasesStandard.PurchaseExpenseVouchers = DocumentPricing.Round(VoucherNet(VoucherType.Payment));
        purchasesStandard.PurchaseExpenseJournalEntries = JournalNet(AccountCategory.Expense);

        VatReturnModelLineDto TotalModelLine(string key, params VatReturnModelLineDto[] rows) => new()
        {
            RowKey = key,
            NetAmountAfterReturns = DocumentPricing.Round(rows.Sum(row => row.NetAmountAfterReturns)),
            Returns = DocumentPricing.Round(rows.Sum(row => row.Returns)),
            CreditNoteAmounts = DocumentPricing.Round(rows.Sum(row => row.CreditNoteAmounts)),
            DebitNoteAmounts = DocumentPricing.Round(rows.Sum(row => row.DebitNoteAmounts)),
            RevenueVouchers = DocumentPricing.Round(rows.Sum(row => row.RevenueVouchers)),
            PurchaseExpenseVouchers = DocumentPricing.Round(rows.Sum(row => row.PurchaseExpenseVouchers)),
            PurchaseExpenseJournalEntries = DocumentPricing.Round(rows.Sum(row => row.PurchaseExpenseJournalEntries)),
            RevenueJournalEntries = DocumentPricing.Round(rows.Sum(row => row.RevenueJournalEntries)),
        };

        var (outAdjustments, inAdjustments) = await ManualVatAdjustmentsAsync(start, end, moduleScope, ct);
        var (carChargesNet, carChargesVat) = await CarChargesInputVatAsync(start, end, moduleScope, ct);
        var outVat = Sum(true, null, vat: true) + VoucherVat(VoucherType.Receipt) + outAdjustments;
        var inVat = Sum(false, null, vat: true) + VoucherVat(VoucherType.Payment) + inAdjustments + carChargesVat;
        return new VatReturnDto
        {
            FromDate = from, ToDate = to,
            ModelLines = new List<VatReturnModelLineDto>
            {
                salesStandard, salesExempt, salesZero, TotalModelLine("salesTotal", salesStandard, salesExempt, salesZero),
                purchasesStandard, purchasesExempt, purchasesZero, TotalModelLine("purchasesTotal", purchasesStandard, purchasesExempt, purchasesZero),
            },
            // هامش الربح ضمن المبيعات الخاضعة (كما كان قبل تمييزه بتصنيف مستقل) ويُعرض تفصيله منفصلاً
            StandardRatedSales = Sum(true, VatCategory.Standard, false) + Sum(true, VatCategory.MarginScheme, false) + VoucherNet(VoucherType.Receipt),
            MarginSchemeSales = Sum(true, VatCategory.MarginScheme, false), MarginSchemeVat = Sum(true, VatCategory.MarginScheme, true), ZeroRatedSales = Sum(true, VatCategory.ZeroRated, false, exports: false),
            ExportSales = Sum(true, VatCategory.ZeroRated, false, exports: true),
            ExemptSales = Sum(true, VatCategory.Exempt, false), OutOfScopeSales = Sum(true, VatCategory.OutOfScope, false),
            OutputVat = outVat, OutputVatAdjustments = outAdjustments,
            StandardRatedPurchases = Sum(false, VatCategory.Standard, false) + VoucherNet(VoucherType.Payment) + carChargesNet, ZeroRatedPurchases = Sum(false, VatCategory.ZeroRated, false),
            ExemptPurchases = Sum(false, VatCategory.Exempt, false), OutOfScopePurchases = Sum(false, VatCategory.OutOfScope, false),
            InputVat = inVat, InputVatAdjustments = inAdjustments,
            NetVatPayable = outVat - inVat,
        };
    }

    public Task<LoadResult> LoadTrialBalanceAsync(DateTime? from, DateTime? to, DataSourceLoadOptions options, string? module = null, Guid? warehouseId = null,
        CancellationToken ct = default)
    {
        if (warehouseId is { } site) _db.EnsureWarehouseAllowed(site);
        return ReportLoader.LoadAsync(TrialBalanceQuery(from, to, module, warehouseId), options, nameof(TrialBalanceItemDto.AccountCode), ct,
            EntityLoader.Asc(nameof(TrialBalanceItemDto.AccountCode)));
    }

    public async Task<LoadResult> LoadAccountStatementEntriesAsync(string accountCode, DateTime? from, DateTime? to, DataSourceLoadOptions options, string? module = null,
        Guid? costCenterId = null, Guid? warehouseId = null, CancellationToken ct = default)
    {
        if (warehouseId is { } site) _db.EnsureWarehouseAllowed(site);
        var account = await AccountAsync(accountCode, ct);
        var (_, rate) = await AccountCurrencyAsync(account, ct);
        if (options != null) StatementSort(options);
        // Sequence فريد في الكشف: هو الفرز الافتراضي والفرز الثانوي الثابت لأي فرز يختاره المستخدم
        return await ReportLoader.LoadAsync(StatementEntries(account, from, to, module, await CostCenterRules.ScopeAsync(_db, costCenterId, ct), rate, warehouseId), options, nameof(AccountLedgerEntryDto.Sequence), ct,
            EntityLoader.Asc(nameof(AccountLedgerEntryDto.Sequence)));
    }

    /// <summary>أرصدة الحسابات؛ مع موقع: من قيود الموقع وحدها (بموقع القيد، بلا قيود الإهلاك الموزعة) لا من الرصيد المخزّن للحساب.</summary>
    public Task<LoadResult> LoadAccountBalancesAsync(DataSourceLoadOptions options, string? module = null, Guid? warehouseId = null, CancellationToken ct = default)
    {
        if (warehouseId is { } site) _db.EnsureWarehouseAllowed(site);
        var moduleScope = ReportModuleScope.Normalize(module);
        IQueryable<AccountBalanceRowDto> rows;
        if (moduleScope == null && warehouseId == null)
        {
            rows = Accounts.Select(a => new AccountBalanceRowDto
            {
                Id = a.Id, Code = a.Code, NameAr = a.NameAr, NameEn = a.NameEn, Type = a.Type, Level = a.Level,
                Balance = a.Balance, IsDebitNature = a.IsDebitNature,
                // الرصيد بإشارته: مدين الطبيعة السالب (بنك مكشوف) يظهر دائناً، ودائن الطبيعة السالب يظهر مديناً
                Debit = a.IsDebitNature ? (a.Balance > 0 ? a.Balance : 0m) : (a.Balance < 0 ? -a.Balance : 0m),
                Credit = a.IsDebitNature ? (a.Balance < 0 ? -a.Balance : 0m) : (a.Balance > 0 ? a.Balance : 0m),
            });
        }
        else
        {
            var totals = from line in Lines
                         join entry in ReportModuleScope.Entries(Entries, moduleScope) on line.JournalEntryId equals entry.Id
                         where warehouseId == null || (entry.WarehouseId == warehouseId && entry.SourceType != DepreciationSource)
                         group line by line.AccountCode into grouped
                         select new { Code = grouped.Key, Debit = grouped.Sum(x => x.Debit), Credit = grouped.Sum(x => x.Credit) };
            rows = from total in totals
                   join account in Accounts on total.Code equals account.Code
                   let balance = account.IsDebitNature ? total.Debit - total.Credit : total.Credit - total.Debit
                   select new AccountBalanceRowDto
                   {
                       Id = account.Id, Code = account.Code, NameAr = account.NameAr, NameEn = account.NameEn, Type = account.Type, Level = account.Level,
                       Balance = balance, IsDebitNature = account.IsDebitNature,
                       Debit = account.IsDebitNature ? (balance > 0 ? balance : 0m) : (balance < 0 ? -balance : 0m),
                       Credit = account.IsDebitNature ? (balance < 0 ? -balance : 0m) : (balance > 0 ? balance : 0m),
                   };
        }
        return EntityLoader.LoadRowsAsync(rows, options, nameof(AccountBalanceRowDto.Id), ct, EntityLoader.Asc(nameof(AccountBalanceRowDto.Code)));
    }

    /// <summary>
    /// دفتر اليومية بسطور القيود: قيود الوحدات المطلوبة والقيود اليدوية دائماً. <paramref name="source"/>: all (الافتراضي) | auto | manual.
    /// </summary>
    public async Task<LoadResult> LoadJournalLedgerAsync(DataSourceLoadOptions options, string? module = null, Guid? costCenterId = null,
        string? source = null, CancellationToken ct = default)
    {
        var moduleScope = ReportModuleScope.Normalize(module);
        var centers = await CostCenterRules.ScopeAsync(_db, costCenterId, ct);
        var entries = ReportModuleScope.LedgerEntries(Entries, moduleScope);
        var manual = ReportModuleScope.Manual(Entries).Select(e => e.Id);
        entries = source?.Trim().ToLowerInvariant() switch
        {
            "manual" => entries.Where(e => manual.Contains(e.Id)),
            "auto" => entries.Where(e => !manual.Contains(e.Id)),
            _ => entries,
        };
        return await EntityLoader.LoadRowsAsync(
            from l in Lines
            join e in entries on l.JournalEntryId equals e.Id
            join c in CostCenters on l.CostCenterId equals (Guid?)c.Id into center
            from c in center.DefaultIfEmpty()
            where (centers == null || (l.CostCenterId != null && centers.Contains(l.CostCenterId.Value)))
            select new JournalLedgerRowDto
            {
                LineId = l.Id, EntryId = e.Id, EntryNumber = e.EntryNumber, Date = e.Date, Description = e.Description,
                AccountCode = l.AccountCode, AccountName = l.AccountName, Debit = l.Debit, Credit = l.Credit, ReferenceType = e.ReferenceType,
                CostCenterId = l.CostCenterId, CostCenterCode = c.Code, CostCenterName = c.NameAr,
            }, options, nameof(JournalLedgerRowDto.LineId), ct,
            EntityLoader.Desc(nameof(JournalLedgerRowDto.Date)), EntityLoader.Desc(nameof(JournalLedgerRowDto.EntryNumber)));
    }
}
