using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public readonly record struct AttendancePayPolicy(int WorkHoursPerDay, decimal OvertimeBasicPremiumPercent)
{
    public static AttendancePayPolicy Legacy => new(AttendancePay.WorkHoursPerDay, AttendancePay.OvertimeBasicPremium * 100);
}

/// <summary>
/// أثر الحضور على الراتب. أجر اليوم = الراتب الثابت ÷ 30، وأجر الساعة = أجر اليوم ÷ 8.
/// الغياب يُخصم بأجر يومه والتأخير بأجر دقائقه. ساعة العمل الإضافي = أجر الساعة + 50% من أجر الساعة الأساسي
/// (نظام العمل، المادة 107).
/// </summary>
public static class AttendancePay
{
    public const int WorkHoursPerDay = 8;
    public const decimal OvertimeBasicPremium = 0.5m;
    private const decimal MinutesPerHour = 60m;

    public static decimal Package(Employee e) => e.BasicSalary + e.HousingAllowance + e.TransportAllowance + e.OtherAllowances;
    internal static decimal Package(EmployeeCompensationValues compensation) => compensation.Package;

    private static decimal HourlyWage(decimal monthly, AttendancePayPolicy policy)
        => monthly / LeaveBalances.PayrollMonthDays / policy.WorkHoursPerDay;

    public static decimal Deduction(Employee e, decimal absentDays, int lateMinutes)
        => Deduction(e, absentDays, lateMinutes, AttendancePayPolicy.Legacy);
    public static decimal Deduction(Employee e, decimal absentDays, int lateMinutes, AttendancePayPolicy policy)
        => DocumentPricing.Round(Package(e) / LeaveBalances.PayrollMonthDays * absentDays + HourlyWage(Package(e), policy) * lateMinutes / MinutesPerHour);
    internal static decimal Deduction(EmployeeCompensationValues compensation, decimal absentDays, int lateMinutes)
        => Deduction(compensation, absentDays, lateMinutes, AttendancePayPolicy.Legacy);
    internal static decimal Deduction(EmployeeCompensationValues compensation, decimal absentDays, int lateMinutes, AttendancePayPolicy policy)
        => DocumentPricing.Round(compensation.Package / LeaveBalances.PayrollMonthDays * absentDays
            + HourlyWage(compensation.Package, policy) * lateMinutes / MinutesPerHour);

    public static decimal Overtime(Employee e, decimal hours)
        => Overtime(e, hours, AttendancePayPolicy.Legacy);
    public static decimal Overtime(Employee e, decimal hours, AttendancePayPolicy policy)
        => DocumentPricing.Round(hours * (HourlyWage(Package(e), policy) + policy.OvertimeBasicPremiumPercent / 100m * HourlyWage(e.BasicSalary, policy)));
    internal static decimal Overtime(EmployeeCompensationValues compensation, decimal hours)
        => Overtime(compensation, hours, AttendancePayPolicy.Legacy);
    internal static decimal Overtime(EmployeeCompensationValues compensation, decimal hours, AttendancePayPolicy policy)
        => DocumentPricing.Round(hours * (HourlyWage(compensation.Package, policy)
            + policy.OvertimeBasicPremiumPercent / 100m * HourlyWage(compensation.BasicSalary, policy)));
}
