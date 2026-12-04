namespace ERP.Core.Models.Shared;

/// <summary>
/// تحويل مخزون بين موقعين: ينقل الكميات دون أثر على إجمالي رصيد الصنف ولا تكلفته ولا الدفاتر
/// (التكلفة موحّدة وحساب المخزون واحد). لا يُعدَّل بعد تسجيله؛ يُصحَّح بتحويل معاكس.
/// </summary>
public class StockTransfer : BaseEntity
{
    public string TransferNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public Guid FromWarehouseId { get; set; }
    public string FromWarehouseName { get; set; } = string.Empty;
    public Guid ToWarehouseId { get; set; }
    public string ToWarehouseName { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public virtual ICollection<StockTransferItem> Items { get; set; } = new List<StockTransferItem>();
}

public class StockTransferItem : BaseEntity
{
    public Guid StockTransferId { get; set; }
    public Guid ItemId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    /// <summary>معامل الوحدة إلى الأساسية (لقطة وقت الحفظ يحددها الخادم من وحدات الصنف؛ 1 = الأساسية).</summary>
    public decimal UnitFactor { get; set; } = 1m;
    public decimal Quantity { get; set; }
    /// <summary>تشغيلة السطر (للصنف المتتبَّع): المختارة، أو ملخص ما خُصِّص تلقائياً بالأقرب انتهاءً.</summary>
    public Guid? ItemBatchId { get; set; }
    public string? BatchNumber { get; set; }
    public DateTime? ExpiryDate { get; set; }
}
