using System.Globalization;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// الفترات المالية: تاريخ إقفال الدفاتر، وإقفال السنة المالية بقيد واحد عبر المحرك المحاسبي يصفّر حسابات
/// الإيرادات والمصروفات عن السنة ويرحّل صافيها إلى الأرباح المبقاة، ثم يقفل الدفاتر حتى نهاية السنة.
/// السنة المقفلة تُعرف بقيد إقفالها القائم؛ عكس القيد يعيد فتحها.
/// </summary>
public class FiscalPeriodService : IFiscalPeriodService
{
    internal const string ClosingSource = "year_closing";

    private readonly ErpDbContext _db;
    private readonly IAccountingPostingService _posting;
    private readonly ITransactionRunner _tx;
    private readonly IAuditService _audit;
    private readonly IPermissionService _permissions;

    public FiscalPeriodService(ErpDbContext db, IAccountingPostingService posting, ITransactionRunner tx, IAuditService audit, IPermissionService permissions)
    {
        _db = db; _posting = posting; _tx = tx; _audit = audit; _permissions = permissions;
    }

    /// <summary>صلاحية تجاوز غياب جرد آخر المدة عند إقفال سنة دورية (المالك وكامل الصلاحيات ضمناً).</summary>
    private Task<bool> CanOverrideMissingPeriodEndAsync(CancellationToken ct) => _permissions.HasPermissionAsync("accounts", ScreenAction.Approve, ct);

    /// <summary>
    /// الجرد الدوري: السنة «مغطاة بالجرد» إن اعتُمد فيها جرد دوري شامل (معتمد، لكل المواقع، بتاريخ داخلها) ولا حركة مخزون بعد تاريخه
    /// حتى نهايتها، فتمثل بضاعة آخر المدة نهاية السنة. يُعتمد الجرد لا قيده (المخزون الصفري لا قيد له).
    /// </summary>
    public async Task<CloseYearCheckDto> CheckCloseYearAsync(int year, CancellationToken ct = default)
    {
        if (year is < 2000 or > 2200) throw new ValidationFailedException(Messages.FiscalYearInvalid);
        var tenant = await _db.Set<Tenant>().AsNoTracking().FirstAsync(ct);
        var (from, to) = YearRange(tenant, year);
        var check = new CloseYearCheckDto { Year = year, Periodic = (await PostingAccounts.SettingsAsync(_db, ct)).IsPeriodic(to) };
        if (!check.Periodic) { check.YearEndCounted = true; return check; }

        check.LastCountDate = await _db.Set<InventoryCount>().AsNoTracking()
            .Where(c => c.Status == InventoryCountStatus.Approved && c.Scope == InventoryCountScope.Items && c.CountType == InventoryCountType.Periodic
                        && c.WarehouseId == null && c.CountDate >= from && c.CountDate < to.AddDays(1))
            .MaxAsync(c => (DateTime?)c.CountDate, ct);
        if (check.LastCountDate is { } counted)
        {
            var after = counted.Date.AddDays(1);
            check.MovementsAfterCount = await _db.Set<StockMovement>().AsNoTracking().CountAsync(m => m.Date >= after && m.Date < to.AddDays(1), ct);
            check.YearEndCounted = check.MovementsAfterCount == 0;
        }
        check.CanOverride = !check.YearEndCounted && await CanOverrideMissingPeriodEndAsync(ct);
        return check;
    }

    /// <summary>نهاية آخر سنة مالية مقفلة بقيد إقفال قائم، أو null.</summary>
    internal static async Task<DateTime?> LastClosedYearEndAsync(ErpDbContext db, Tenant tenant, CancellationToken ct)
    {
        var closed = await ClosedYearsAsync(db, ct);
        return closed.Count == 0 ? null : YearRange(tenant, closed.Max()).To;
    }

    /// <summary>السنة المالية التي يقع فيها التاريخ.</summary>
    internal static (DateTime From, DateTime To) YearOf(Tenant tenant, DateTime date)
    {
        foreach (var y in new[] { date.Year, date.Year + 1 })
        {
            var range = YearRange(tenant, y);
            if (date.Date >= range.From && date.Date <= range.To) return range;
        }
        return YearRange(tenant, date.Year);
    }

    public async Task<FiscalPeriodStatusDto> GetAsync(CancellationToken ct = default)
        => ToStatus(await _db.Set<Tenant>().AsNoTracking().FirstAsync(ct), await ClosedYearsAsync(ct));

    public async Task<FiscalPeriodStatusDto> SetLockAsync(SetPeriodLockDto r, CancellationToken ct = default)
    {
        var tenant = await _db.Set<Tenant>().FirstAsync(ct);
        var closed = await ClosedYearsAsync(ct);
        var target = r.LockedThrough?.Date;
        if (target > SaudiTime.Today) throw new ValidationFailedException(Messages.PeriodLockDateInFuture);
        // السنة المقفلة تبقى مقفلة: فتحها يكون بعكس قيد إقفالها أولاً
        var lastClosedEnd = closed.Count == 0 ? (DateTime?)null : YearRange(tenant, closed.Max()).To;
        if (lastClosedEnd != null && (target == null || target < lastClosedEnd))
            throw new ConflictException(string.Format(Messages.CannotUnlockClosedYear, lastClosedEnd));

        var previous = tenant.BooksLockedThrough;
        tenant.BooksLockedThrough = target;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("PERIOD_LOCK_CHANGED", nameof(Tenant), tenant.Id.ToString(),
            $"تغيير تاريخ إقفال الدفاتر: {Show(previous)} ← {Show(target)}", ct);
        return ToStatus(tenant, closed);
    }

    public Task<YearClosingResultDto> CloseYearAsync(CloseYearRequestDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var tenant = await _db.Set<Tenant>().FirstAsync(token);
            if (r.Year is < 2000 or > 2200) throw new ValidationFailedException(Messages.FiscalYearInvalid);
            var (from, to) = YearRange(tenant, r.Year);
            if (to >= SaudiTime.Today) throw new ValidationFailedException(string.Format(Messages.FiscalYearNotEnded, to));
            if ((await ClosedYearsAsync(token)).Contains(r.Year)) throw new ConflictException(string.Format(Messages.FiscalYearAlreadyClosed, r.Year));

            // الجرد الدوري: لا إقفال بلا جرد آخر مدة يمثل نهاية السنة، إلا بتجاوز صريح بسبب ممن له الصلاحية (يُسجَّل في التدقيق)
            var check = await CheckCloseYearAsync(r.Year, token);
            var overridden = false;
            if (!check.YearEndCounted)
            {
                if (!r.OverrideMissingPeriodEnd)
                    throw new ConflictException(check.LastCountDate is { } last
                        ? string.Format(Messages.PeriodicYearEndCountStale, r.Year, last, check.MovementsAfterCount)
                        : string.Format(Messages.PeriodicYearEndCountMissing, r.Year));
                if (string.IsNullOrWhiteSpace(r.OverrideReason)) throw new ValidationFailedException(Messages.YearCloseOverrideReasonRequired);
                if (!await CanOverrideMissingPeriodEndAsync(token)) throw new ForbiddenException(Messages.YearCloseOverrideForbidden);
                overridden = true;
            }

            // صافي حركة كل حساب إيراد/مصروف خلال السنة (من سطور القيود، لا من الأرصدة الجارية)، لكل مركز تكلفة على حدة
            // فيُقفل رصيد كل مركز أيضاً لا رصيد الحساب وحده
            var end = to.AddDays(1);
            var movements = await (from l in _db.Set<JournalEntryLine>().AsNoTracking()
                                   join e in _db.Set<JournalEntry>().AsNoTracking() on l.JournalEntryId equals e.Id
                                   join a in _db.Set<Account>().AsNoTracking() on l.AccountId equals a.Id
                                   where e.Date >= @from && e.Date < end
                                   group l by new { a.Id, a.Code, l.CostCenterId } into g
                                   select new { g.Key.Id, g.Key.Code, g.Key.CostCenterId, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) }).ToListAsync(token);
            var types = await _db.Set<Account>().AsNoTracking()
                .Where(a => a.Type == AccountCategory.Revenue || a.Type == AccountCategory.Expense).ToDictionaryAsync(a => a.Id, a => a.Type, token);

            // كل سطر إقفال على الحساب بمعرّفه من سطور القيود (الرمز الحالي للعرض والترتيب)
            var lines = new List<PostingLine>();
            decimal revenues = 0, expenses = 0;
            foreach (var m in movements.Where(m => types.ContainsKey(m.Id)).OrderBy(m => m.Code))
            {
                var net = m.Debit - m.Credit; // موجب = رصيد مدين يُقفل بدائن، والعكس
                if (net == 0) continue;
                var account = new AccountRef(m.Code, m.Id);
                lines.Add(net > 0 ? new PostingLine(account, 0, net, null, m.CostCenterId) : new PostingLine(account, -net, 0, null, m.CostCenterId));
                if (types[m.Id] == AccountCategory.Revenue) revenues -= net; else expenses += net;
            }
            var profit = revenues - expenses;

            var result = new YearClosingResultDto { Year = r.Year, FromDate = from, ToDate = to, TotalRevenues = revenues, TotalExpenses = expenses, NetProfit = profit };
            var lockedBefore = tenant.BooksLockedThrough;
            if (lines.Count > 0)
            {
                await DefaultAccounts.EnsureAsync(_db, token, DefaultAccounts.RetainedEarnings);
                if (profit != 0)
                    lines.Add(profit > 0 ? PostingLine.For(SystemAccounts.Ref(_db, DefaultAccounts.RetainedEarnings), 0, profit) : PostingLine.For(SystemAccounts.Ref(_db, DefaultAccounts.RetainedEarnings), -profit, 0));

                // قيد الإقفال يؤرَّخ بآخر يوم في السنة: إن كانت السنة مقفلة يدوياً تُفتح لحظة ترحيله ضمن المعاملة نفسها
                if (lockedBefore >= to) { tenant.BooksLockedThrough = to.AddDays(-1); await _db.SaveChangesAsync(token); }
                var journal = await _posting.PostAsync(new GenericPostingRequest
                {
                    Date = to, Description = $"قيد إقفال السنة المالية {r.Year}",
                    SourceType = ClosingSource, SourceNumber = r.Year.ToString(CultureInfo.InvariantCulture), Lines = lines,
                }, token);
                result.JournalEntryId = journal.JournalEntryId;
                result.JournalEntryNumber = journal.EntryNumber;
            }

            tenant.BooksLockedThrough = lockedBefore > to ? lockedBefore : to;
            await _db.SaveChangesAsync(token);
            await _audit.LogAsync("FISCAL_YEAR_CLOSED", nameof(Tenant), r.Year.ToString(CultureInfo.InvariantCulture),
                $"إقفال السنة المالية {r.Year} ({from:yyyy-MM-dd} – {to:yyyy-MM-dd}): صافي {profit:0.00}، القيد {result.JournalEntryNumber ?? "—"}", token);
            if (overridden)
                await _audit.LogAsync("FISCAL_YEAR_CLOSE_OVERRIDE", nameof(Tenant), r.Year.ToString(CultureInfo.InvariantCulture),
                    $"إقفال السنة المالية {r.Year} في الجرد الدوري بلا جرد آخر مدة يمثل نهايتها"
                    + (check.LastCountDate is { } lastCount ? $" (آخر جرد {lastCount:yyyy-MM-dd} وبعده {check.MovementsAfterCount} حركة)" : " (لا جرد)")
                    + $" — السبب: {r.OverrideReason!.Trim()}", token);
            result.OverriddenMissingPeriodEnd = overridden;
            result.BooksLockedThrough = tenant.BooksLockedThrough.Value;
            return result;
        }, ct);

    /// <summary>
    /// إعادة فتح سنة مقفلة بعكس قيد إقفالها: الدفاتر تُفتح حتى نهاية السنة المقفلة السابقة (أو كلها)، ثم يُعكس القيد بتاريخه
    /// فيعود صافي السنة إلى حساباتها ولا يمسّ قائمة دخل سنة أخرى. السنة اللاحقة المقفلة تُفتح أولاً، لأن إقفالها بُني على هذه.
    /// </summary>
    public Task<PostingResult> ReopenYearAsync(Guid closingEntryId, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var entry = await _db.Set<JournalEntry>().AsNoTracking().FirstOrDefaultAsync(e => e.Id == closingEntryId && e.SourceType == ClosingSource, token)
                ?? throw new NotFoundException(Messages.JournalEntryNotFound);
            if (entry.Status == JournalEntryStatus.Reversed) throw new ConflictException(Messages.JournalEntryAlreadyReversed);
            var year = int.Parse(entry.ReferenceNumber!, NumberStyles.None, CultureInfo.InvariantCulture);
            var closed = await ClosedYearsAsync(token);
            if (closed.Any(y => y > year)) throw new ConflictException(string.Format(Messages.ReopenLaterYearFirst, closed.Max()));

            var tenant = await _db.Set<Tenant>().FirstAsync(token);
            var previous = tenant.BooksLockedThrough;
            var earlier = closed.Where(y => y < year).ToList();
            tenant.BooksLockedThrough = earlier.Count == 0 ? null : YearRange(tenant, earlier.Max()).To;
            await _db.SaveChangesAsync(token);

            var reversal = await _posting.ReverseAsync(entry.Id, $"إعادة فتح السنة المالية {year}", token);
            await _audit.LogAsync("FISCAL_YEAR_REOPENED", nameof(Tenant), year.ToString(CultureInfo.InvariantCulture),
                $"إعادة فتح السنة المالية {year} بعكس القيد {entry.EntryNumber} بالقيد {reversal.EntryNumber}؛ تاريخ إقفال الدفاتر: {Show(previous)} ← {Show(tenant.BooksLockedThrough)}", token);
            return reversal;
        }, ct);

    private Task<List<int>> ClosedYearsAsync(CancellationToken ct) => ClosedYearsAsync(_db, ct);

    private static async Task<List<int>> ClosedYearsAsync(ErpDbContext db, CancellationToken ct)
        => (await db.Set<JournalEntry>().AsNoTracking()
                .Where(e => e.SourceType == ClosingSource && e.Status == JournalEntryStatus.Posted).Select(e => e.ReferenceNumber).ToListAsync(ct))
            .Select(n => int.TryParse(n, NumberStyles.None, CultureInfo.InvariantCulture, out var y) ? y : 0).Where(y => y > 0).Distinct().OrderBy(y => y).ToList();

    /// <summary>السنة المالية تُسمّى بسنة نهايتها؛ بدايتها من إعداد المنشأة (MM-dd) ونهايتها قبل بداية التالية بيوم.</summary>
    internal static (DateTime From, DateTime To) YearRange(Tenant tenant, int year)
    {
        if (!DateTime.TryParseExact(tenant.FinancialYearStart, "MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            start = new DateTime(2000, 1, 1);
        var startYear = start is { Month: 1, Day: 1 } ? year : year - 1;
        var from = new DateTime(startYear, start.Month, Math.Min(start.Day, DateTime.DaysInMonth(startYear, start.Month)));
        return (from, from.AddYears(1).AddDays(-1));
    }

    private static FiscalPeriodStatusDto ToStatus(Tenant t, List<int> closed) => new()
    {
        BooksLockedThrough = t.BooksLockedThrough, FinancialYearStart = t.FinancialYearStart, FinancialYearEnd = t.FinancialYearEnd, ClosedYears = closed,
    };

    private static string Show(DateTime? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "—";
}
