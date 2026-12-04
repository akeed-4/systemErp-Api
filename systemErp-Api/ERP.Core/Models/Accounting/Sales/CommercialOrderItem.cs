
namespace ERP.Core.Models.Accounting;

public class CommercialOrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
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
    public Guid? RfqItemId { get; set; }
    public Guid? RequisitionItemId { get; set; }
    public Guid? QuotationItemId { get; set; }
    /// <summary>سعر وحدة الاستلام والفوترة قبل الضريبة: (الصافي بعد الخصم + نصيب التكاليف الإضافية) ÷ الكمية. فارغ = السعر − الخصم.</summary>
    public decimal? LandedUnitPrice { get; set; }

    public virtual CommercialOrder Order { get; set; } = null!;
}
