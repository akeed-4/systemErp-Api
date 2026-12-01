using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

internal sealed record EmployeeCompensationValues(
    decimal BasicSalary,
    decimal HousingAllowance,
    decimal TransportAllowance,
    decimal OtherAllowances,
    decimal RecurringDeductions,
    decimal EmployeeGosiRate,
    decimal EmployerGosiRate)
{
    public decimal Package => BasicSalary + HousingAllowance + TransportAllowance + OtherAllowances;

    public static EmployeeCompensationValues FromEmployee(Employee employee) => new(
        employee.BasicSalary, employee.HousingAllowance, employee.TransportAllowance, employee.OtherAllowances,
        0, employee.EmployeeGosiRate, employee.EmployerGosiRate);
}

internal static class EmployeeCompensationResolver
{
    public static async Task<Dictionary<Guid, EmployeeCompensationValues>> LoadForAsync(
        ErpDbContext db, IEnumerable<Guid> employeeIds, DateTime asOf, CancellationToken ct)
    {
        var ids = employeeIds.Distinct().ToList();
        if (ids.Count == 0) return new();

        var rows = await db.Set<EmployeeCompensationHistory>().AsNoTracking()
            .Where(h => ids.Contains(h.EmployeeId) && h.EffectiveFrom <= asOf.Date)
            .OrderByDescending(h => h.EffectiveFrom)
            .ToListAsync(ct);

        return rows.GroupBy(h => h.EmployeeId).ToDictionary(
            group => group.Key,
            group =>
            {
                var latest = group.First();
                return new EmployeeCompensationValues(
                    latest.BasicSalary, latest.HousingAllowance, latest.TransportAllowance, latest.OtherAllowances,
                    latest.RecurringDeductions, latest.EmployeeGosiRate, latest.EmployerGosiRate);
            });
    }

    public static EmployeeCompensationValues For(
        Employee employee, IReadOnlyDictionary<Guid, EmployeeCompensationValues> values)
        => values.TryGetValue(employee.Id, out var value) ? value : EmployeeCompensationValues.FromEmployee(employee);
}
