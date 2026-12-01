namespace ERP.Core.DTOs.Accounting;

public sealed class VatRateConfigurationDto
{
    public Guid Id { get; set; }
    public decimal Rate { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

public sealed class SaveVatRateConfigurationDto
{
    public decimal Rate { get; set; }
    public DateTime EffectiveFrom { get; set; }
}
