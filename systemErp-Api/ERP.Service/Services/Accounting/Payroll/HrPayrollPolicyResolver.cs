using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

public static class HrPayrollPolicyResolver
{
    public static async Task<AttendancePayPolicy> ForAsync(ErpDbContext db, DateTime asOf, CancellationToken ct = default)
    {
        var settings = await db.Set<HrPayrollSettings>().AsNoTracking()
            .Where(s => s.EffectiveFrom <= asOf.Date)
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefaultAsync(ct);
        return settings == null
            ? AttendancePayPolicy.Legacy
            : new AttendancePayPolicy(settings.WorkHoursPerDay, settings.OvertimeBasicPremiumPercent);
    }
}
