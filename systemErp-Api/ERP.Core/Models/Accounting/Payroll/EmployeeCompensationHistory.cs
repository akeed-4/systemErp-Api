namespace ERP.Core.Models.Accounting;

/// <summary>سجل ثابت لبنود تعويض الموظف ونسب التأمينات السارية من تاريخ محدد.</summary>
public class EmployeeCompensationHistory : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal RecurringDeductions { get; set; }
    public decimal EmployeeGosiRate { get; set; }
    public decimal EmployerGosiRate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
