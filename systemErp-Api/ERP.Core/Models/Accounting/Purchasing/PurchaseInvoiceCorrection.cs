namespace ERP.Core.Models.Accounting;

/// <summary>نوع مستند تصحيح فاتورة المشتريات المرحّلة.</summary>
public enum PurchaseCorrectionType
{
    /// <summary>تصحيح السعر أو الخصم (والضريبة بإشعار المورد): لا حركة كمية، وفرق التكلفة على حركة الشراء الأصلية.</summary>
    PriceAdjustment = 1,
    /// <summary>نقل مراكز التكلفة: قيد إعادة تصنيف على الحسابات نفسها بين المركزين، بتاريخ التصحيح.</summary>
    CostCenterReclass = 2,
    /// <summary>زيادة كمية: فاتورة مشتريات تكميلية مرتبطة بالأصل، بقيدها وحركتها.</summary>
    SupplementaryQuantity = 3
}

/// <summary>حالة مستند التصحيح. الاعتماد المسبق (إن انطبقت سياسة) يحجزه محرك الاعتماد على عملية الترحيل نفسها.</summary>
public enum PurchaseCorrectionStatus
{
    Draft = 1,
    Posted = 2,
    Cancelled = 3
}

/// <summary>
/// مستند تصحيح فاتورة مشتريات مرحّلة: يعالج الفرق وحده بتاريخه وقيده المستقلين، فلا يُمس قيد الفاتورة ولا حركتها ولا الفترات المقفلة.
/// الفاتورة الأصلية تبقى كما رُحّلت، وتتبعها تصحيحاتها بـ <see cref="OriginalInvoiceId"/>.
/// </summary>
public class PurchaseInvoiceCorrection : BaseEntity
{
    public string CorrectionNumber { get; set; } = string.Empty;
    /// <summary>تاريخ التصحيح: في فترة مفتوحة، ولا يسبق تاريخ الفاتورة.</summary>
    public DateTime Date { get; set; }
    public PurchaseCorrectionType Type { get; set; }
    public PurchaseCorrectionStatus Status { get; set; } = PurchaseCorrectionStatus.Draft;

    public Guid OriginalInvoiceId { get; set; }
    public string OriginalInvoiceNumber { get; set; } = string.Empty;
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }

    public string Reason { get; set; } = string.Empty;
    /// <summary>إشعار المورد الضريبي: شرط لأي فرق في ضريبة المدخلات.</summary>
    public string? SupplierNoteNumber { get; set; }
    public DateTime? SupplierNoteDate { get; set; }
    /// <summary>يُعدَّل فرق الضريبة (بإشعار المورد)؛ false = الضريبة كما رُحّلت والفرق على الصافي وحده.</summary>
    public bool AdjustVat { get; set; }
    public string? Notes { get; set; }

    /// <summary>عملة الفاتورة الأصلية وسعر صرفها: الفرق يُقوَّم بسعر الأصل لا بسعر يوم التصحيح.</summary>
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; } = 1;
    /// <summary>خصم الفاتورة قبل التصحيح وبعده (تصحيح السعر).</summary>
    public decimal OriginalInvoiceDiscount { get; set; }
    public decimal CorrectedInvoiceDiscount { get; set; }

    // الفروق بعملة الفاتورة، بإشارتها: السالب يُنقص المستحق للمورد
    public decimal NetDifference { get; set; }
    public decimal VatDifference { get; set; }
    public decimal TotalDifference { get; set; }
    // بالعملة الأساسية
    public decimal BaseNetDifference { get; set; }
    public decimal BaseVatDifference { get; set; }

    // أثر الترحيل
    /// <summary>ما تغيّرت به قيمة المخزون الباقي فعلاً.</summary>
    public decimal InventoryAmount { get; set; }
    /// <summary>حصة ما خرج من المخزون (تكلفة المبيعات) أو ما لا تمتصه طريقة التكلفة (فرق السعر)، أو المشتريات في الجرد الدوري.</summary>
    public decimal ExpensedAmount { get; set; }
    public string? ExpensedAccountCode { get; set; }
    public Guid? ExpensedAccountId { get; set; }
    /// <summary>حساب التسوية لفاتورة بلا حساب مورد (نقدية): خزينة أو بنك يختاره المستخدم.</summary>
    public string? SettlementAccountCode { get; set; }
    public Guid? SettlementAccountId { get; set; }

    /// <summary>الفاتورة التكميلية (زيادة الكمية).</summary>
    public Guid? SupplementaryInvoiceId { get; set; }
    public string? SupplementaryInvoiceNumber { get; set; }

    public Guid? JournalEntryId { get; set; }
    public Guid? CancelJournalEntryId { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? PostedAt { get; set; }
    public string? PostedBy { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancelReason { get; set; }

    public virtual ICollection<PurchaseInvoiceCorrectionLine> Lines { get; set; } = new List<PurchaseInvoiceCorrectionLine>();
}

/// <summary>سطر مستند التصحيح: لقطة سطر الأصل وقيمه قبل التصحيح وبعده وفروقه، وحركة الشراء التي تغيّرت تكلفتها.</summary>
public class PurchaseInvoiceCorrectionLine : BaseEntity
{
    public Guid CorrectionId { get; set; }
    public int LineNo { get; set; }
    /// <summary>سطر الفاتورة الأصلية؛ فارغ لسطر الفاتورة التكميلية.</summary>
    public Guid? OriginalLineId { get; set; }
    public Guid ItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal UnitFactor { get; set; } = 1;
    public Guid? WarehouseId { get; set; }
    /// <summary>صنف له رصيد تحركه الفاتورة نفسها؛ false = بند خدمة/مصروف (فرقه على حساب المشتريات الخدمية).</summary>
    public bool IsStockLine { get; set; }

    // الكميات بوحدة السطر
    public decimal OriginalQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal NetQuantity { get; set; }

    // تصحيح السعر: بطريقة تسعير الفاتورة (شامل/غير شامل الضريبة)
    public decimal OriginalUnitPrice { get; set; }
    public decimal CorrectedUnitPrice { get; set; }
    public decimal OriginalDiscount { get; set; }
    public decimal CorrectedDiscount { get; set; }
    public decimal VatRate { get; set; }
    public decimal OriginalVatAmount { get; set; }
    public decimal CorrectedVatAmount { get; set; }
    /// <summary>فرق صافي السطر وضريبته على كميته الصافية، بعملة الفاتورة.</summary>
    public decimal NetDifference { get; set; }
    public decimal VatDifference { get; set; }
    /// <summary>فرق تكلفة الوحدة الأساسية بالعملة الأساسية، مضافاً إلى تكلفة حركة الشراء.</summary>
    public decimal BaseUnitCostDelta { get; set; }
    public Guid? StockMovementId { get; set; }
    public Guid? CostCenterId { get; set; }

    // نقل مراكز التكلفة
    public Guid? FromCostCenterId { get; set; }
    public Guid? ToCostCenterId { get; set; }
    public decimal ReclassAmount { get; set; }

    // الكمية الإضافية (الفاتورة التكميلية): بوحدة سطر الأصل وسعره ما لم يُحدَّد غيره
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }

    public virtual PurchaseInvoiceCorrection Correction { get; set; } = null!;
}
