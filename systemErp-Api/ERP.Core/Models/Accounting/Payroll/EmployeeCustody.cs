namespace ERP.Core.Models.Accounting;

/// <summary>سجل عهدة فردية للموظف؛ تبقى السجلات المعادة محفوظة للتدقيق.</summary>
public class EmployeeCustody : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? ConditionAtIssue { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? ConditionAtReturn { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = EmployeeCustodyStatuses.Active;
}

public static class EmployeeCustodyStatuses
{
    public const string Active = "active";
    public const string Returned = "returned";
}
