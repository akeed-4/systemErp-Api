
namespace ERP.Core.Models.Accounting;

public class QuotationItem : BaseEntity
{
    public Guid QuotationId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    /// <summary>معامل الوحدة إلى الأساسية (لقطة وقت الحفظ يحددها الخادم من وحدات الصنف؛ 1 = الأساسية).</summary>
    public decimal UnitFactor { get; set; } = 1m;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal VatRate { get; set; } = 15m;
    public decimal VatAmount { get; set; }
    public decimal TotalBeforeVat { get; set; }
    public decimal TotalAfterVat { get; set; }
    /// <summary>موقع السطر (فارغ = موقع المستند)؛ ينتقل إلى سطر الفاتورة عند التحويل.</summary>
    public Guid? WarehouseId { get; set; }
    /// <summary>مركز تكلفة السطر (فارغ = بلا مركز)؛ ينتقل إلى سطر الفاتورة عند التحويل.</summary>
    public Guid? CostCenterId { get; set; }
    /// <summary>سطر طلب عرض الأسعار المقابل (عرض RFQ).</summary>
    public Guid? RfqItemId { get; set; }

    public virtual Quotation Quotation { get; set; } = null!;
}
