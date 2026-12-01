namespace ERP.Core.DTOs.Shared;

public sealed class BulkUpdateProductVatCategoryDto
{
    public List<Guid> ProductIds { get; set; } = new();
    public VatCategory VatCategory { get; set; }
    public string? VatExemptionReasonCode { get; set; }
}
