namespace ERP.Core.Models.Shared;

/// <summary>
/// وحدة بديلة مرتبطة بالصنف (كرتون، علبة، رول...) بمعامل تحويلها إلى وحدة الصنف الأساسية <see cref="Product.Unit"/>:
/// 1 من هذه الوحدة = <see cref="Factor"/> من الوحدة الأساسية. المخزون والتكلفة بالوحدة الأساسية دائماً، والوحدة البديلة
/// للإدخال في المستند وحده (سطر الفاتورة يحفظ وحدته ومعاملها لقطةً فلا يغيّره تعديل الصنف لاحقاً).
/// </summary>
public class ProductUnit : BaseEntity
{
    public Guid ProductId { get; set; }
    public virtual Product Product { get; set; } = null!;
    /// <summary>رمز الوحدة من دليل الوحدات <see cref="UnitOfMeasure.Code"/>.</summary>
    public string UnitCode { get; set; } = string.Empty;
    /// <summary>كم وحدة أساسية في وحدة واحدة من هذه (أكبر من صفر؛ أقل من 1 لوحدة أصغر من الأساسية كالسنتيمتر للمتر).</summary>
    public decimal Factor { get; set; } = 1m;
    public int SortOrder { get; set; }
    /// <summary>سعر بيع تجاري لهذه الوحدة؛ الفارغ = سعر الأساسية × المعامل.</summary>
    public decimal? SellingPrice { get; set; }
    /// <summary>سعر شراء مقترح لهذه الوحدة (اختياري)؛ التكلفة الفعلية من المستند دائماً.</summary>
    public decimal? PurchasePrice { get; set; }
    public bool AllowSale { get; set; } = true;
    public bool AllowPurchase { get; set; } = true;
    /// <summary>الوحدة الموقوفة لا تُختار في المستندات الجديدة، وتبقى في القديمة كما حُفظت.</summary>
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }
}

/// <summary>
/// باركود إضافي لوحدة من وحدات الصنف (الأساسية أو البديلة)، وقد يكون للوحدة أكثر من باركود. الباركود فريد في المنشأة كلها
/// (مع <see cref="Product.Barcode"/> الذي يبقى الباركود الرئيسي للوحدة الأساسية). قراءة الباركود تحدد الصنف والوحدة معاً.
/// </summary>
public class ProductUnitBarcode : BaseEntity
{
    public Guid ProductId { get; set; }
    public virtual Product Product { get; set; } = null!;
    /// <summary>وحدة الباركود: <see cref="Product.Unit"/> أو إحدى <see cref="Product.Units"/>.</summary>
    public string UnitCode { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    /// <summary>نوع الرمز للطباعة: <see cref="ProductBarcodeTypes"/>.</summary>
    public string BarcodeType { get; set; } = ProductBarcodeTypes.Code128;
    public int SortOrder { get; set; }
}

public static class ProductBarcodeTypes
{
    public const string Ean13 = "ean13";
    public const string Code128 = "code128";
    public static bool IsValid(string? t) => t is Ean13 or Code128;
}
