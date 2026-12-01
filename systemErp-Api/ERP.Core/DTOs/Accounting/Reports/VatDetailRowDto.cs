using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class VatDetailRowDto
{
    public Guid Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public InvoiceKind Kind { get; set; }
    public InvoiceType InvoiceType { get; set; }
    public VatCategory TaxType { get; set; }
    public decimal VatRate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal DocumentAmount { get; set; }
    public decimal CollectedVat { get; set; }
    public decimal PaidVat { get; set; }
    public decimal TotalIncludingVat { get; set; }
    public string? WarehouseNameAr { get; set; }
    public string? WarehouseNameEn { get; set; }
    public string? UserName { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public string? VatNumber { get; set; }
    public string? CostCenterNameAr { get; set; }
    public string? CostCenterNameEn { get; set; }
}
