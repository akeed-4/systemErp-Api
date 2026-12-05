namespace ERP.Core.DTOs.Accounting;

public partial class CreateInvoiceDto
{
    /// <summary>معرّف طلب الإنشاء يولّده النموذج عند فتحه ويعيد إرساله مع كل محاولة: إعادة الطلب نفسه تُرجع المستند الأول ولا تُنشئ نسخة ثانية (AUD-04).</summary>
    public Guid? ClientRequestId { get; set; }

    /// <summary>
    /// إنشاء بترحيل من شاشة المستند: تُقيَّم سياسات الاعتماد داخل معاملة الإنشاء نفسها؛ إن انطبقت سياسة تبقى مسودة
    /// بطلب اعتماد، وإلا تُرحَّل فوراً. أي فشل في الترحيل (رصيد غير كافٍ...) يلغي الفاتورة كلها فلا تُحفظ مسودة يتيمة.
    /// </summary>
    public bool ApplyApprovalPolicy { get; set; }
    /// <summary>الرقم اليدوي (يُعتمد فقط إن كان نوع المستند مضبوطاً يدوياً؛ وإلا يصدره السرفر).</summary>
    public string InvoiceNumber { get; set; } = string.Empty;
    /// <summary>داخلي: مستند ينشئه النظام (نقاط البيع، التحويل من عقد/طلب...) فيبقى ترقيمه تلقائياً دائماً.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool SystemGenerated { get; set; }
    /// <summary>
    /// داخلي: فاتورة مستخلص عقد مقاولات لا تخضع لفحص الحد الائتماني للعميل؛ سقفها العقد المعتمد (الكميات المتعاقد عليها)،
    /// والعمل منفَّذ فعلاً فلا يُؤخَّر إثبات استحقاقه. لا يُقرأ من الطلب فلا يتجاوز به عميل API الحد.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool SkipCreditLimit { get; set; }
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
    /// <summary>البائع (موظف نشط) لفاتورة البيع؛ يُهمل لغيرها، والمرتجع يرث بائع أصله.</summary>
    public Guid? SellerEmployeeId { get; set; }
    /// <summary>المعدة المستأجرة المرتبطة بهذا السطر في فاتورة المؤجر فقط.</summary>
    public Guid? ProjectResourceId { get; set; }
    /// <summary>السطر الأصلي الذي يشير إليه هذا السطر في مرتجع فاتورة.</summary>
    public Guid? OriginalInvoiceItemId { get; set; }
    /// <summary>مراكز التكلفة لحسابات قيد الفاتورة كما اختارها المستخدم في قسم القيد (حساب واحد = مركز واحد). فارغ = بلا اختيار.</summary>
    public List<JournalCostCenterDto> JournalCostCenters { get; set; } = new();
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
    /// <summary>الباقي المسلَّم للعميل نقداً (بيان)؛ يُقبل مع دفع فيه نقد وإلا يُصفَّر.</summary>
    public decimal ChangeAmount { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal ExchangeRate { get; set; } = 1.0m;
    /// <summary>المعالجة الضريبية للفاتورة كلها؛ غير «أساسي» يجعل كل الأسطر صفرية/معفاة بنسبة 0.</summary>
    public InvoiceVatTreatment VatTreatment { get; set; } = InvoiceVatTreatment.Standard;
    /// <summary>سبب الهيئة (VATEX) لمعالجة الفاتورة غير الأساسية؛ يُنسخ لكل الأسطر.</summary>
    public string? VatTreatmentReasonCode { get; set; }
    /// <summary>طريقة التسعير: «غير شامل» افتراضياً (الطلبات القديمة والمستندات المحوّلة)، و«شامل» بصلاحيته.</summary>
    public InvoicePricingMethod PricingMethod { get; set; } = InvoicePricingMethod.Exclusive;
    /// <summary>
    /// فاتورة البيع «غير مسلّمة»: لا صرف عند الترحيل، والأصناف المادية تخرج ببيانات التسليم من موقع كل سطر. false (الافتراضي) = «مسلّمة».
    /// لا يُقبل لغير فاتورة البيع العامة (نقطة البيع، المعارض، الفواتير الآلية) ولا مع الأصناف المجمّعة/المركّبة.
    /// </summary>
    public bool DeliveryDeferred { get; set; }
    /// <summary>العنوان المختصر للعنوان الوطني للمشتري (4 حروف + 4 أرقام)؛ فاتورة البيع وحدها.</summary>
    public string? PartyShortAddress { get; set; }
    /// <summary>رابط موقع العميل على الخريطة؛ إلزامي مع العنوان الوطني للفاتورة التي تحتاج توصيلاً.</summary>
    public string? PartyLocationUrl { get; set; }
    /// <summary>فاتورة بيع تحتاج توصيلاً للعميل: «غير مسلّمة» حتماً، ولا تُحفظ إلا بالعنوان الوطني ورابط الموقع، وينتقلان لبيان التسليم.</summary>
    public bool RequiresShipping { get; set; }
    /// <summary>
    /// عنوان التوصيل لفاتورة البيع (لقطة ثابتة منفصلة عن عنوان المشتري): عنوان من عناوين العميل (DeliveryLocationId) تُعبّأ حقوله الفارغة منه،
    /// أو عنوان مُدخل. فارغ = التوصيل على عنوان المشتري.
    /// </summary>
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
    public decimal Subtotal { get; set; }
    public decimal ItemsDiscountTotal { get; set; }
    public decimal InvoiceDiscount { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal ExciseTaxTotal { get; set; }
    public decimal VatTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal TotalCost { get; set; }
    public decimal GrossProfit { get; set; }
    public string Status { get; set; } = "posted";
    public ZatcaSubmissionStatus ZatcaStatus { get; set; } = ZatcaSubmissionStatus.NotSubmitted;
    public string? ZatcaHash { get; set; }
    public string? ZatcaQrCode { get; set; }
    public string? ZatcaUblXml { get; set; }
    public string? ZatcaPih { get; set; }
    public string? ZatcaValidationMessages { get; set; }
    /// <summary>خيار الشاشة «إرسال للهيئة»؛ فارغ = حسب إعداد المنشأة (الإرسال التلقائي عند الحفظ).</summary>
    public bool? SendToZatca { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string? Notes { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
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
    public List<InvoiceItemDto> Items { get; set; } = new();
    public List<InvoicePaymentSplitDto> PaymentSplits { get; set; } = new();
    /// <summary>أسطر السيارات: تُرسل بدل Items في فواتير الشراء/البيع متعددة السيارات.</summary>
    public List<InvoiceVehicleLineDto> VehicleLines { get; set; } = new();
    /// <summary>دفعات السيارات (فاتورة شراء): سطر لكل دفعة بشواصيها، بدل VehicleLines.</summary>
    public List<InvoiceVehicleBatchDto> VehicleBatches { get; set; } = new();
    /// <summary>مسودة قائمة يُعاين قيدها: شواصيها المحفوظة لا تُعدّ تكراراً. في التعديل يُؤخذ من المسار، وفي الإنشاء يُتجاهل.</summary>
    public Guid? ExistingInvoiceId { get; set; }
    /// <summary>فاتورة بيع: المستخدم أكّد بيع سيارات بشاسيه مؤقت بعد التحذير (يُستبدل بالحقيقي لاحقاً من بطاقتها).</summary>
    public bool AllowTemporaryChassis { get; set; }
    /// <summary>داخلي: البنود اشتُقّت من أسطر السيارات (تُعاد اشتقاقها إن أُعيد تنفيذ الطلب بعد تعارض تزامن).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool ItemsDerivedFromVehicles { get; set; }
    /// <summary>داخلي: خصم الفاتورة المنقول إلى أسطر السيارات (يُصفَّر InvoiceDiscount بعده)، ليُعاد توزيعه إن أُعيد تنفيذ الطلب.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal? VehicleInvoiceDiscount { get; set; }
    /// <summary>
    /// داخلي: مراكز التكلفة منقولة من المستند المصدر (عقد، أمر شراء) الذي اختيرت عليه بصلاحيته، فلا تُشترط صلاحية
    /// تعيين المركز على الفاتورة الناتجة. لا يُقبل من الطلب.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool CostCenterFromSource { get; set; }
}
