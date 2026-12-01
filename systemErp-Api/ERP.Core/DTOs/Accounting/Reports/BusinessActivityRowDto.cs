using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class BusinessActivityRowDto
{
    public Guid Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public InvoiceKind? Kind { get; set; }
    public InvoiceType? InvoiceType { get; set; }
    public VoucherType? VoucherType { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; } = 1m;
    public string? PartyName { get; set; }
    public string? WarehouseNameAr { get; set; }
    public string? WarehouseNameEn { get; set; }
    public string? UserName { get; set; }
    public string? CostCenterNameAr { get; set; }
    public string? CostCenterNameEn { get; set; }
}
