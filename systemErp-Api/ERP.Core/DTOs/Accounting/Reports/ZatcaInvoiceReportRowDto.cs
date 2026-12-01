namespace ERP.Core.DTOs.Accounting;

public class ZatcaInvoiceReportRowDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public InvoiceKind Kind { get; set; }
    public InvoiceType InvoiceType { get; set; }
    public InvoiceVatTreatment VatTreatment { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public string? PartyVatNumber { get; set; }
    public string? Notes { get; set; }
    public decimal VatTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string? WarehouseName { get; set; }
    public string? CreatedByUserName { get; set; }
    public ZatcaSubmissionStatus ZatcaStatus { get; set; }
}
