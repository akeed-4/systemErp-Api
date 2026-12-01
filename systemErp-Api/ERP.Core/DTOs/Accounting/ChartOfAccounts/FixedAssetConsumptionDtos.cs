namespace ERP.Core.DTOs.Accounting;

public class FixedAssetConsumptionRequestDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool HideZero { get; set; }
}

public class FixedAssetConsumptionReportDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool HideZero { get; set; }
    public List<FixedAssetConsumptionRowDto> Rows { get; set; } = new();
    public FixedAssetConsumptionTotalsDto Totals { get; set; } = new();
}

public class FixedAssetConsumptionRowDto
{
    public Guid FixedAssetId { get; set; }
    public string AssetCode { get; set; } = string.Empty;
    public string AccountCode { get; set; } = string.Empty;
    public string AccountNameAr { get; set; } = string.Empty;
    public string AccountNameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public decimal OpeningCost { get; set; }
    public DateTime PurchaseDate { get; set; }
    public decimal DepreciationRate { get; set; }
    public decimal Additions { get; set; }
    public decimal Disposals { get; set; }
    public decimal ClosingCost { get; set; }
    public decimal OpeningAccumulatedDepreciation { get; set; }
    public decimal FullPeriodDepreciation { get; set; }
    public decimal AssetAndAdditionsDepreciation { get; set; }
    public decimal DisposedAccumulatedDepreciation { get; set; }
    public decimal DisposedBookValue { get; set; }
    public decimal ClosingAccumulatedDepreciation { get; set; }
    public decimal CurrentBookValue { get; set; }
}

public class FixedAssetConsumptionTotalsDto
{
    public decimal OpeningCost { get; set; }
    public decimal Additions { get; set; }
    public decimal Disposals { get; set; }
    public decimal ClosingCost { get; set; }
    public decimal OpeningAccumulatedDepreciation { get; set; }
    public decimal FullPeriodDepreciation { get; set; }
    public decimal AssetAndAdditionsDepreciation { get; set; }
    public decimal DisposedAccumulatedDepreciation { get; set; }
    public decimal DisposedBookValue { get; set; }
    public decimal ClosingAccumulatedDepreciation { get; set; }
    public decimal CurrentBookValue { get; set; }
}
