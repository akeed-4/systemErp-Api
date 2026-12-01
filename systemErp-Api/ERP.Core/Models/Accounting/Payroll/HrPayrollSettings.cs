namespace ERP.Core.Models.Accounting;

/// <summary>سياسة احتساب أجر الساعة والعمل الإضافي السارية من تاريخ محدد؛ السجلات تاريخية وغير قابلة للتعديل.</summary>
public class HrPayrollSettings : BaseEntity
{
    public DateTime EffectiveFrom { get; set; }
    public int WorkHoursPerDay { get; set; }
    /// <summary>علاوة الإضافي فوق أجر الساعة الاعتيادي، كنسبة مئوية.</summary>
    public decimal OvertimeBasicPremiumPercent { get; set; }
    public string? Notes { get; set; }
}
