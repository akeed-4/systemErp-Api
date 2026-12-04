namespace ERP.Core.DTOs.Shared;

/// <summary>وحدة بديلة للصنف: رمزها من دليل الوحدات ومعامل تحويلها إلى وحدته الأساسية (1 منها = المعامل من الأساسية).</summary>
public class ProductUnitDto
{
    public Guid Id { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public decimal Factor { get; set; } = 1m;
    public int SortOrder { get; set; }
    /// <summary>سعر بيع الوحدة؛ الفارغ = سعر الأساسية × المعامل.</summary>
    public decimal? SellingPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public bool AllowSale { get; set; } = true;
    public bool AllowPurchase { get; set; } = true;
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

/// <summary>باركود إضافي لوحدة من وحدات الصنف (الأساسية أو البديلة).</summary>
public class ProductUnitBarcodeDto
{
    public Guid Id { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    /// <summary>ean13 | code128 (الفارغ = code128، أو ean13 إن كان 13 رقماً صحيح التحقق).</summary>
    public string? BarcodeType { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>نتيجة قراءة باركود: الصنف والوحدة المرتبطة به ومعاملها وسعر بيعها.</summary>
public class ProductBarcodeMatchDto
{
    public ProductDto Product { get; set; } = null!;
    public string UnitCode { get; set; } = string.Empty;
    public decimal Factor { get; set; } = 1m;
    /// <summary>سعر بيع الوحدة: سعرها المحدد، وإلا سعر الأساسية × المعامل.</summary>
    public decimal SellingPrice { get; set; }
    public decimal? PurchasePrice { get; set; }
    public string Barcode { get; set; } = string.Empty;
}
