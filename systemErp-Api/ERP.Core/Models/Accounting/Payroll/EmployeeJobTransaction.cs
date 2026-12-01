namespace ERP.Core.Models.Accounting;

/// <summary>سجل غير قابل للتعديل لتغييرات الوظيفة التنظيمية للموظف.</summary>
public class EmployeeJobTransaction : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public string? PreviousDepartment { get; set; }
    public string? Department { get; set; }
    public string? PreviousBranch { get; set; }
    public string? Branch { get; set; }
    public string? PreviousManager { get; set; }
    public string? Manager { get; set; }
    public string? PreviousJobTitle { get; set; }
    public string? JobTitle { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public static class EmployeeJobTransactionTypes
{
    public const string Transfer = "transfer";
    public const string Promotion = "promotion";
    public const string Assignment = "assignment";
    public const string JobChange = "job_change";
    public static readonly string[] All = { Transfer, Promotion, Assignment, JobChange };
}
