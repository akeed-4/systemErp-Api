using ERP.Core.Models.Accounting;

namespace ERP.Core.DTOs.Accounting;

/// <summary>إنشاء/تعديل مسودة تصحيح فاتورة مشتريات، وهو نفسه طلب المعاينة.</summary>
public class SavePurchaseInvoiceCorrectionDto
{
    public Guid OriginalInvoiceId { get; set; }
    public PurchaseCorrectionType Type { get; set; } = PurchaseCorrectionType.PriceAdjustment;
    /// <summary>تاريخ التصحيح (فارغ = اليوم): في فترة مفتوحة ولا يسبق تاريخ الفاتورة.</summary>
    public DateTime? Date { get; set; }
    public string Reason { get; set; } = string.Empty;
    /// <summary>يُعدَّل فرق ضريبة المدخلات: يشترط رقم إشعار المورد وتاريخه.</summary>
    public bool AdjustVat { get; set; }
    public string? SupplierNoteNumber { get; set; }
    public DateTime? SupplierNoteDate { get; set; }
    public string? Notes { get; set; }
    /// <summary>خصم الفاتورة المصحَّح (تصحيح السعر)؛ فارغ = كما هو.</summary>
    public decimal? CorrectedInvoiceDiscount { get; set; }
    /// <summary>حساب الخزينة/البنك للتسوية: إلزامي للفاتورة التي ليس لموردها حساب.</summary>
    public string? SettlementAccountCode { get; set; }
    public Guid? SettlementAccountId { get; set; }
    public List<SavePurchaseInvoiceCorrectionLineDto> Lines { get; set; } = new();
}

/// <summary>
/// سطر التصحيح على سطر من الفاتورة. تصحيح السعر: السعر و/أو الخصم المصحّحان (الفارغ = كما هو). نقل المراكز: المركز الجديد.
/// زيادة الكمية: الكمية الإضافية بوحدة السطر، وسعرها (الفارغ = سعر السطر الحالي) وخصمها.
/// </summary>
public class SavePurchaseInvoiceCorrectionLineDto
{
    public Guid OriginalLineId { get; set; }
    public decimal? CorrectedUnitPrice { get; set; }
    public decimal? CorrectedDiscount { get; set; }
    public Guid? ToCostCenterId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal Discount { get; set; }
}

public class PurchaseInvoiceCorrectionDto
{
    public Guid Id { get; set; }
    public string CorrectionNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public PurchaseCorrectionType Type { get; set; }
    public PurchaseCorrectionStatus Status { get; set; }
    public Guid OriginalInvoiceId { get; set; }
    public string OriginalInvoiceNumber { get; set; } = string.Empty;
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool AdjustVat { get; set; }
    public string? SupplierNoteNumber { get; set; }
    public DateTime? SupplierNoteDate { get; set; }
    public string? Notes { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; }
    public decimal OriginalInvoiceDiscount { get; set; }
    public decimal CorrectedInvoiceDiscount { get; set; }
    public decimal NetDifference { get; set; }
    public decimal VatDifference { get; set; }
    public decimal TotalDifference { get; set; }
    public decimal BaseNetDifference { get; set; }
    public decimal BaseVatDifference { get; set; }
    public decimal InventoryAmount { get; set; }
    public decimal ExpensedAmount { get; set; }
    public string? ExpensedAccountCode { get; set; }
    public string? SettlementAccountCode { get; set; }
    public Guid? SettlementAccountId { get; set; }
    public Guid? SupplementaryInvoiceId { get; set; }
    public string? SupplementaryInvoiceNumber { get; set; }
    public Guid? JournalEntryId { get; set; }
    public Guid? CancelJournalEntryId { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PostedAt { get; set; }
    public string? PostedBy { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancelReason { get; set; }
    public List<PurchaseInvoiceCorrectionLineDto> Lines { get; set; } = new();
}

public class PurchaseInvoiceCorrectionLineDto
{
    public Guid Id { get; set; }
    public int LineNo { get; set; }
    public Guid? OriginalLineId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal UnitFactor { get; set; }
    public Guid? WarehouseId { get; set; }
    public bool IsStockLine { get; set; }
    public decimal OriginalQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal NetQuantity { get; set; }
    public decimal OriginalUnitPrice { get; set; }
    public decimal CorrectedUnitPrice { get; set; }
    public decimal OriginalDiscount { get; set; }
    public decimal CorrectedDiscount { get; set; }
    public decimal VatRate { get; set; }
    public decimal OriginalVatAmount { get; set; }
    public decimal CorrectedVatAmount { get; set; }
    public decimal NetDifference { get; set; }
    public decimal VatDifference { get; set; }
    public decimal BaseUnitCostDelta { get; set; }
    public Guid? CostCenterId { get; set; }
    public Guid? FromCostCenterId { get; set; }
    public Guid? ToCostCenterId { get; set; }
    public decimal ReclassAmount { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
}

/// <summary>
/// أثر تعديل فاتورة مشتريات مرحّلة: لكل سطر كميته وما أُرجع منه وما استُهلك من حركة شرائه وما يتاح الآن في موقعه،
/// وأسعاره السارية (بعد التصحيحات المرحّلة)، والتصحيحات القائمة على الفاتورة، وما يُسمح به من مسارات التعديل.
/// </summary>
public class PurchaseInvoiceCorrectionImpactDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public string? SupplierName { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; }
    public InvoicePricingMethod PricingMethod { get; set; }
    public decimal InvoiceDiscount { get; set; }
    public bool HasSupplierAccount { get; set; }
    /// <summary>تقبل الفاتورة مستند تصحيح (مرحّلة، مشتريات، ليست «غير مستلمة»)؛ وإلا السبب.</summary>
    public bool CanCorrect { get; set; }
    public string? CannotCorrectReason { get; set; }
    /// <summary>تلت ترحيلَ الفاتورة حركاتٌ على أصنافها: التعديل الكامل (عكس وإعادة ترحيل) ممنوع.</summary>
    public bool HasLaterMovements { get; set; }
    /// <summary>التعديل الكامل ممكن: لا حركات لاحقة ولا تصحيحات ولا مانع آخر معروف.</summary>
    public bool CanFullEdit { get; set; }
    public string? OpenDraftNumber { get; set; }
    public Guid? OpenDraftId { get; set; }
    public List<PurchaseInvoiceCorrectionImpactLineDto> Lines { get; set; } = new();
    public List<PurchaseInvoiceCorrectionSummaryDto> Corrections { get; set; } = new();
}

public class PurchaseInvoiceCorrectionImpactLineDto
{
    public Guid LineId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal UnitFactor { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? CostCenterId { get; set; }
    public bool IsStockLine { get; set; }
    /// <summary>سطر لا يُصحَّح سعره بهذا المستند (مجمّع/مركّب، أو مورد معدات مستأجرة لمراكز التكلفة).</summary>
    public bool Locked { get; set; }
    // بوحدة السطر
    public decimal Quantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal NetQuantity { get; set; }
    /// <summary>ما خرج من كمية حركة شراء هذا السطر (بيع/صرف/مرتجع) بعد ترحيلها.</summary>
    public decimal ConsumedQuantity { get; set; }
    /// <summary>رصيد الصنف المتاح الآن في موقع السطر.</summary>
    public decimal AvailableQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalBeforeVat { get; set; }
}

public class PurchaseInvoiceCorrectionSummaryDto
{
    public Guid Id { get; set; }
    public string CorrectionNumber { get; set; } = string.Empty;
    public PurchaseCorrectionType Type { get; set; }
    public PurchaseCorrectionStatus Status { get; set; }
    public DateTime Date { get; set; }
    public decimal TotalDifference { get; set; }
    public string? SupplementaryInvoiceNumber { get; set; }
}

/// <summary>قيد التصحيح كما سيُرحَّل (محاكاة في معاملة تُلغى): أسطره وأثره على المخزون والتكلفة.</summary>
public class PurchaseInvoiceCorrectionJournalDto
{
    public decimal InventoryAmount { get; set; }
    public decimal ExpensedAmount { get; set; }
    public string? ExpensedAccountCode { get; set; }
    public List<PurchaseInvoiceCorrectionJournalLineDto> Lines { get; set; } = new();
    /// <summary>زيادة الكمية: قيد الفاتورة التكميلية المتوقعة.</summary>
    public InvoiceJournalDto? SupplementaryJournal { get; set; }
}

public class PurchaseInvoiceCorrectionJournalLineDto
{
    public string AccountCode { get; set; } = string.Empty;
    public string? AccountName { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public Guid? CostCenterId { get; set; }
}

public class CancelPurchaseInvoiceCorrectionDto
{
    public string Reason { get; set; } = string.Empty;
}
