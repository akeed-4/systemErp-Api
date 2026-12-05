namespace ERP.Core.DTOs.Accounting;

public partial class InvoiceDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid Uuid { get; set; }
    public DateTime IssueDate { get; set; }
    public string IssueTime { get; set; } = string.Empty;
    public InvoiceKind Kind { get; set; } = InvoiceKind.Sales;
    public InvoiceType InvoiceType { get; set; }
    public string PartyName { get; set; } = string.Empty;
    public Guid? PartyId { get; set; }
    public string? PartyPhone { get; set; }
    public string? PartyEmail { get; set; }
    public string? PartyVatNumber { get; set; }
    public string? PartyCrNumber { get; set; }
    /// <summary>الهوية الأخرى للمشتري (نوعها ورقمها) عند غياب السجل التجاري.</summary>
    public string? PartyIdType { get; set; }
    public string? PartyIdNumber { get; set; }
    public string? PartyAddress { get; set; }
    /// <summary>الموقع الذي تدخل إليه/تخرج منه أصناف الفاتورة (الافتراضي عند عدم التحديد).</summary>
    public Guid? WarehouseId { get; set; }
    /// <summary>مركز التكلفة الافتراضي للأسطر: يُنسخ لكل سطر بلا مركز عند الحفظ، فالمركز الفعلي محفوظ على السطر وقيده.</summary>
    public Guid? CostCenterId { get; set; }
    /// <summary>مراكز التكلفة المختارة لحسابات قيد الفاتورة.</summary>
    public List<JournalCostCenterDto> JournalCostCenters { get; set; } = new();
    public string? WarehouseName { get; set; }
    /// <summary>البائع (موظف) في فاتورة البيع ومرتجعها.</summary>
    public Guid? SellerEmployeeId { get; set; }
    public string? SellerName { get; set; }
    /// <summary>العنوان الوطني للطرف (إلزامي لمشتري الفاتورة الضريبية): الشارع، رقم المبنى، الحي، المدينة، الرمز البريدي، الدولة.</summary>
    public string? PartyStreet { get; set; }
    public string? PartyBuildingNo { get; set; }
    public string? PartyDistrict { get; set; }
    public string? PartyCity { get; set; }
    public string? PartyPostalCode { get; set; }
    public string? PartyAdditionalNo { get; set; }
    /// <summary>رمز الدولة (SA افتراضياً)؛ المشتري خارج المملكة لا يُشترط له رقم ضريبي سعودي.</summary>
    public string? PartyCountry { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    /// <summary>رمز طريقة الدفع المؤسَّسة في النظام (جدول طرق الدفع): يُرحَّل على حسابها المرتبط. فارغ = أول طريقة فعّالة من النوع.</summary>
    public string? PaymentMethodCode { get; set; }
    public bool IsSplitPayment { get; set; }
    /// <summary>الباقي المسلَّم للعميل نقداً (يُطبع؛ المستلم نقداً = النقد + الباقي).</summary>
    public decimal ChangeAmount { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; } = 1.0m;
    /// <summary>المعالجة الضريبية للفاتورة كلها؛ غير «أساسي» يجعل كل الأسطر صفرية/معفاة بنسبة 0.</summary>
    public InvoiceVatTreatment VatTreatment { get; set; } = InvoiceVatTreatment.Standard;
    /// <summary>سبب الهيئة (VATEX) لمعالجة الفاتورة غير الأساسية؛ يُنسخ لكل الأسطر.</summary>
    public string? VatTreatmentReasonCode { get; set; }
    /// <summary>طريقة تسعير الفاتورة المحفوظة: UnitPrice/Discount/InvoiceDiscount بها، والإجماليات صافية دائماً.</summary>
    public InvoicePricingMethod PricingMethod { get; set; } = InvoicePricingMethod.Exclusive;
    public decimal Subtotal { get; set; }
    public decimal ItemsDiscountTotal { get; set; }
    public decimal InvoiceDiscount { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal ExciseTaxTotal { get; set; }
    public decimal VatTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal TotalCost { get; set; }
    public decimal GrossProfit { get; set; }
    public string Status { get; set; } = "draft";
    public ZatcaSubmissionStatus ZatcaStatus { get; set; } = ZatcaSubmissionStatus.NotSubmitted;
    public string? ZatcaHash { get; set; }
    public string? ZatcaQrCode { get; set; }
    public string? ZatcaUblXml { get; set; }
    public string? ZatcaPih { get; set; }
    public string? ZatcaValidationMessages { get; set; }
    public bool SendToZatca { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string? Notes { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? ProjectName { get; set; }
    public string? ProjectNameEn { get; set; }
    public bool IsReturn { get; set; }
    public Guid? OriginalInvoiceId { get; set; }
    public string? OriginalInvoiceNumber { get; set; }
    public string? ReturnReason { get; set; }
    public string? RevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (RevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? RevenueAccountId { get; set; }
    public string? InventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryAccountId { get; set; }
    public string? CogsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (CogsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? CogsAccountId { get; set; }
    public string? SettlementAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (SettlementAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? SettlementAccountId { get; set; }
    /// <summary>المتبقي على الجزء الآجل بعد السندات الموزّعة والمرتجعات (0 للمسودة والنقدية).</summary>
    public decimal AmountDue { get; set; }
    /// <summary>
    /// حالة تسليم فاتورة البيع المرحّلة (محسوبة، للعرض فقط) <see cref="InvoiceDeliveryStatuses"/>؛ null لغير فاتورة البيع المرحّلة.
    /// </summary>
    public string? DeliveryStatus { get; set; }
    /// <summary>فاتورة البيع «غير مسلّمة»: المخزون يخرج ببيانات التسليم لا بالفاتورة.</summary>
    public bool DeliveryDeferred { get; set; }
    /// <summary>العنوان المختصر للعنوان الوطني للمشتري (4 حروف + 4 أرقام)؛ فاتورة البيع وحدها.</summary>
    public string? PartyShortAddress { get; set; }
    /// <summary>رابط موقع العميل على الخريطة؛ إلزامي مع العنوان الوطني للفاتورة التي تحتاج توصيلاً.</summary>
    public string? PartyLocationUrl { get; set; }
    /// <summary>فاتورة بيع تحتاج توصيلاً للعميل: «غير مسلّمة» حتماً، ولا تُحفظ إلا بموقع توصيل (عنوان أو إحداثيات أو رابط)، وينتقل لبيان التسليم.</summary>
    public bool RequiresShipping { get; set; }
    /// <summary>لقطة عنوان التوصيل (فاتورة البيع وحدها)؛ فارغة = عنوان المشتري.</summary>
    public Guid? DeliveryLocationId { get; set; }
    public string? DeliveryAddress { get; set; }
    public string? DeliveryShortAddress { get; set; }
    public string? DeliveryBuildingNo { get; set; }
    public string? DeliveryStreet { get; set; }
    public string? DeliveryDistrict { get; set; }
    public string? DeliveryCity { get; set; }
    public string? DeliveryPostalCode { get; set; }
    public string? DeliveryAdditionalNo { get; set; }
    public decimal? DeliveryLatitude { get; set; }
    public decimal? DeliveryLongitude { get; set; }
    public string? DeliveryLocationUrl { get; set; }
    public string? DeliveryContactName { get; set; }
    public string? DeliveryContactPhone { get; set; }
    public string? DeliveryVerificationStatus { get; set; }
    /// <summary>يبقى في الفاتورة ما يُسلَّم ببيان جديد (المتبقي بعد المرتجع المالي والبيانات النشطة).</summary>
    public bool DeliveryRemaining { get; set; }
    public List<InvoiceItemDto> Items { get; set; } = new();
    public List<InvoicePaymentSplitDto> PaymentSplits { get; set; } = new();
    /// <summary>أسطر السيارات: تُرسل بدل Items في فواتير الشراء/البيع متعددة السيارات.</summary>
    public List<InvoiceVehicleLineDto> VehicleLines { get; set; } = new();
    public List<InvoiceVehicleBatchDto> VehicleBatches { get; set; } = new();
}

/// <summary>حالات تسليم فاتورة البيع (محسوبة من بياناتها، مستقلة عن حالة الفاتورة والسداد).</summary>
public static class InvoiceDeliveryStatuses
{
    /// <summary>لا أصناف مادية تُسلَّم (خدمات/بنود وصفية) أو أُرجع كل شيء مالياً.</summary>
    public const string NotRequired = "not_required";
    /// <summary>لا بيان تسليم نشط عليها.</summary>
    public const string NotDelivered = "not_delivered";
    /// <summary>عليها بيانات لم يُؤكَّد استلام أي منها بعد (بانتظار الخروج أو في الطريق).</summary>
    public const string InProgress = "in_progress";
    /// <summary>أُكّد استلام جزء، والباقي لم يُسلَّم أو ما زال في الطريق.</summary>
    public const string PartiallyDelivered = "partially_delivered";
    /// <summary>كل المتبقي سُلّم وأُكّد استلامه (أو الفاتورة ناتجة عن بيان تسليم).</summary>
    public const string Delivered = "delivered";
}
