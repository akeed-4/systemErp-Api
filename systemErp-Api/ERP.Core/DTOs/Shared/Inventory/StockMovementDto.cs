namespace ERP.Core.DTOs.Shared;

public partial class StockMovementDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid ItemId { get; set; }
    public Guid? WarehouseId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public StockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal? UnitPrice { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public decimal RemainingStock { get; set; }
    public decimal RemainingQuantity { get; set; }
    public string? Notes { get; set; }
    public string? SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string? CounterAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (CounterAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? CounterAccountId { get; set; }
    /// <summary>
    /// تغيّر القيمة الدفترية للصنف بهذه الحركة (موجب للإضافة، سالب للصرف) = قيمته بعدها − قبلها، والقيمة = الرصيد × التكلفة مقرّبة لهللة.
    /// يُرحَّل هذا المبلغ نفسه فيبقى حساب المخزون مساوياً لقيمة الأصناف بلا فروق تقريب. محفوظ على الحركة (StockMovement.ValueChange).
    /// </summary>
    public decimal ValueChange { get; set; }
    /// <summary>ملخص تشغيلات الحركة للعرض (الصنف المتتبَّع).</summary>
    public string? BatchSummary { get; set; }
    /// <summary>توزيع الحركة على التشغيلات (يُملأ عند التسجيل فقط).</summary>
    public List<BatchAllocationDto> Batches { get; set; } = new();
}
