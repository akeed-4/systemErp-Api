namespace ERP.Core.Models.Accounting;

/// <summary>وثيقة موظف متعددة السجلات مثل التأشيرات والبطاقات والتصاريح والمستندات المخصصة.</summary>
public class EmployeeDocument : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; }
    public DateTime? IssueDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Issuer { get; set; }
    public string? Notes { get; set; }
}
