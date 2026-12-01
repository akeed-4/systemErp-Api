namespace ERP.Core.Models.Accounting;

/// <summary>دفعة راتب مستقلة مرتبطة بسطر موظف في مسير مرحّل؛ تُحفظ كمسودة ثم تُرحّل أو تُعكس.</summary>
public class PayrollDisbursement : BaseEntity
{
    public string DisbursementNumber { get; set; } = string.Empty;
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethodCode { get; set; } = string.Empty;
    public string PaymentAccountCode { get; set; } = string.Empty;
    public Guid? PaymentAccountId { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = PayrollDisbursementStatuses.Draft;
    public Guid? JournalEntryId { get; set; }

    public virtual PayrollRun? PayrollRun { get; set; }
    public virtual Employee? Employee { get; set; }
}

public static class PayrollDisbursementStatuses
{
    public const string Draft = "draft";
    public const string Posted = "posted";
    public const string Reversed = "reversed";
}
