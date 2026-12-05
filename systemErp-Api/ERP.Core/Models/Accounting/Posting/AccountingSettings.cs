namespace ERP.Core.Models.Accounting;

/// <summary>
/// إعدادات الحسابات المحاسبية للمنشأة (صف واحد). كل حساب فارغ يعود لحسابه الافتراضي في الشجرة، فالمنشأة بلا إعداد
/// تُرحِّل كما كانت. الحساب المحدد يدوياً في المستند يتقدم دائماً على الإعداد.
/// </summary>
public class AccountingSettings : BaseEntity
{
    public InventorySystem InventoryMethod { get; set; } = InventorySystem.Perpetual;
    /// <summary>أول يوم تسري فيه الطريقة الحالية (بداية سنة مالية)؛ فارغ = منذ البداية.</summary>
    public DateTime? InventoryMethodEffectiveFrom { get; set; }
    /// <summary>الطريقة السارية قبل InventoryMethodEffectiveFrom.</summary>
    public InventorySystem? PreviousInventoryMethod { get; set; }

    // الجرد المستمر
    public string? InventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryAccountId { get; set; }
    public string? CogsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل CogsAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? CogsAccountId { get; set; }
    public string? InventoryShortageAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryShortageAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryShortageAccountId { get; set; }
    public string? InventorySurplusAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventorySurplusAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventorySurplusAccountId { get; set; }

    // فواتير الصرف والاستلام المخزني: الحساب المقابل الافتراضي (المستند يغيّره). فارغ = 532 مصروفات الصرف المخزني / 424 واردات مخزنية بلا فاتورة
    public string? InventoryIssueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryIssueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryIssueAccountId { get; set; }
    public string? InventoryReceiptAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryReceiptAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryReceiptAccountId { get; set; }
    /// <summary>صرف لمشروع: تكلفة المشروع أو الأعمال تحت التنفيذ (فارغ = 517 تكلفة مواد المشاريع).</summary>
    public string? InventoryProjectIssueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryProjectIssueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryProjectIssueAccountId { get; set; }
    /// <summary>استلام رصيد افتتاحي (فارغ = 33 الأرصدة الافتتاحية).</summary>
    public string? InventoryOpeningReceiptAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryOpeningReceiptAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryOpeningReceiptAccountId { get; set; }

    // الجرد الدوري (إلزامية عند اختياره)
    public string? PurchasesAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل PurchasesAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? PurchasesAccountId { get; set; }
    public string? PurchaseReturnsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل PurchaseReturnsAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? PurchaseReturnsAccountId { get; set; }
    public string? OpeningInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل OpeningInventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? OpeningInventoryAccountId { get; set; }
    public string? EndingInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل EndingInventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? EndingInventoryAccountId { get; set; }

    // المبيعات
    public string? SalesRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل SalesRevenueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? SalesRevenueAccountId { get; set; }
    public string? SalesReturnsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل SalesReturnsAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? SalesReturnsAccountId { get; set; }

    // ضريبة القيمة المضافة
    public string? OutputVatAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل OutputVatAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? OutputVatAccountId { get; set; }
    public string? InputVatAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InputVatAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InputVatAccountId { get; set; }
    public string? OutputExciseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل OutputExciseAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? OutputExciseAccountId { get; set; }

    // ---- عقود جدول الكميات (المستخلصات): بلا افتراضي؛ الفوترة التي تحتاج حساباً غير محدد تُرفض برسالة الإعداد الناقص ----
    /// <summary>دفعات مقدمة مستلمة من العملاء على العقود (التزام): يُقيَّد عليها إيراد فاتورة الدفعة، ويُسترد منها بالمستخلصات.</summary>
    public string? ContractAdvancesReceivedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractAdvancesReceivedAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractAdvancesReceivedAccountId { get; set; }
    /// <summary>دفعات مقدمة مدفوعة لمقاولي الباطن (أصل).</summary>
    public string? ContractAdvancesPaidAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractAdvancesPaidAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractAdvancesPaidAccountId { get; set; }
    /// <summary>محتجزات ضمان حسن التنفيذ لدى العملاء (أصل).</summary>
    public string? ContractRetentionReceivableAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractRetentionReceivableAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractRetentionReceivableAccountId { get; set; }
    /// <summary>محتجزات ضمان حسن التنفيذ لمقاولي الباطن (التزام).</summary>
    public string? ContractRetentionPayableAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractRetentionPayableAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractRetentionPayableAccountId { get; set; }
    /// <summary>غرامات تأخير مفروضة علينا في عقود العملاء (مصروف).</summary>
    public string? ContractPenaltiesExpenseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractPenaltiesExpenseAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractPenaltiesExpenseAccountId { get; set; }
    /// <summary>غرامات تأخير نفرضها على مقاولي الباطن (إيراد).</summary>
    public string? ContractPenaltiesIncomeAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractPenaltiesIncomeAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractPenaltiesIncomeAccountId { get; set; }
    /// <summary>الخصومات الأخرى على المستخلصات (مصروف في عقود العملاء، إيراد/استرداد في عقود الموردين).</summary>
    public string? ContractOtherDeductionsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractOtherDeductionsAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractOtherDeductionsAccountId { get; set; }
    /// <summary>
    /// مواد مشاريع تحت التنفيذ (أصل): يُحمَّل عليها صرف مواد المشروع من الموقع (بدل المصروف)، وتُخفَّض بتكلفة المواد
    /// المختارة في المستخلص عند فوترته (إلى تكلفة الإيرادات).
    /// </summary>
    public string? ProjectMaterialsWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectMaterialsWipAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectMaterialsWipAccountId { get; set; }
    /// <summary>تكلفة إيرادات العقود (مصروف): التكلفة الفعلية لمواد المستخلص المفوتر، مقابل المواد تحت التنفيذ.</summary>
    public string? ContractCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ContractCostOfRevenueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ContractCostOfRevenueAccountId { get; set; }
    /// <summary>تكلفة عمالة المشاريع (مصروف بمركز المشروع): ساعات العمالة والمهندسين المعتمدة في التقارير اليومية بسعرها المعياري.</summary>
    public string? ProjectLaborCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectLaborCostAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectLaborCostAccountId { get; set; }
    /// <summary>تكلفة معدات المشاريع المملوكة (مصروف بمركز المشروع): ساعات تشغيلها المعتمدة بسعرها المعياري.</summary>
    public string? ProjectEquipmentCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectEquipmentCostAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectEquipmentCostAccountId { get; set; }
    /// <summary>
    /// تكاليف محمّلة على المشاريع (مصروف دائن الطبيعة بلا مركز): مقابل قيد التحميل، فلا يتغير إجمالي مصروف المنشأة؛
    /// الرواتب والإهلاك الفعلية تبقى على حساباتها، والفرق بينها وبين المحمّل انحراف سعر.
    /// </summary>
    public string? ProjectAbsorbedCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectAbsorbedCostAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectAbsorbedCostAccountId { get; set; }
    /// <summary>تكلفة معدات مستأجرة للمشاريع (مصروف بمركز المشروع): استحقاق ساعاتها المعتمدة في التقارير اليومية بشروط إيجارها.</summary>
    public string? ProjectRentedEquipmentCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectRentedEquipmentCostAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectRentedEquipmentCostAccountId { get; set; }
    /// <summary>
    /// إيجار معدات مستحق (التزام بلا مركز، منفصل عن حسابات الموردين): مقابل الاستحقاق حتى تصل فاتورة المؤجر فتسوّيه.
    /// ليس ذمة مورد ولا فاتورة ضريبية.
    /// </summary>
    public string? ProjectAccruedRentalAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectAccruedRentalAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectAccruedRentalAccountId { get; set; }
    /// <summary>
    /// بضاعة مستلمة لم تُفوتر (التزام): سند استلام مشتريات المشروع يقيّد مدين المواد تحت التنفيذ / دائن هذا الحساب بسعره، وفاتورة
    /// المورد من السند تسوّيه (مدين هذا الحساب / دائن المورد). مواد المشروع لا تدخل الموقع العام ولا متوسط تكلفة الصنف.
    /// </summary>
    public string? ProjectGoodsReceivedNotInvoicedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ProjectGoodsReceivedNotInvoicedAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ProjectGoodsReceivedNotInvoicedAccountId { get; set; }

    // ---- ورش السيارات (إضافة workshop): تكلفة أمر العمل تحت التنفيذ حتى فوترته (لا افتراضي؛ تُهيّأ بزرها أو عند أول ترحيل) ----
    /// <summary>أعمال ورشة تحت التنفيذ (أصل): قطع الغيار المصروفة والعمالة المحمّلة والخدمات الخارجية لأوامر العمل المفتوحة.</summary>
    public string? WorkshopWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل WorkshopWipAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? WorkshopWipAccountId { get; set; }
    /// <summary>عمالة ورشة محمّلة (مصروف دائن الطبيعة): مقابل تحميل ساعات الفنيين بتكلفتها المعيارية؛ الرواتب الفعلية على حساباتها.</summary>
    public string? WorkshopAbsorbedLaborAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل WorkshopAbsorbedLaborAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? WorkshopAbsorbedLaborAccountId { get; set; }
    /// <summary>تكلفة إيرادات الورشة (مصروف): تكلفة أسطر أمر العمل المفوترة للعميل، تُنقل من تحت التنفيذ عند الفوترة.</summary>
    public string? WorkshopCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل WorkshopCostOfRevenueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? WorkshopCostOfRevenueAccountId { get; set; }
    /// <summary>مصروف ضمان أعمال الورشة (مصروف): تكلفة أسطر الضمان والأعمال الداخلية غير المفوترة.</summary>
    public string? WorkshopWarrantyExpenseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل WorkshopWarrantyExpenseAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? WorkshopWarrantyExpenseAccountId { get; set; }

    // ---- تأجير المعدات (إضافة equipment_rental) ----
    /// <summary>إيراد تأجير المعدات (إيراد): الإيجار والساعات الإضافية والمشغّل والنقل في فواتير التأجير.</summary>
    public string? RentalRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل RentalRevenueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? RentalRevenueAccountId { get; set; }
    /// <summary>إيراد تعويضات وغرامات التأجير (إيراد): التلفيات والتأخير؛ طبيعتها الضريبية تُحدَّد لكل رسم.</summary>
    public string? RentalCompensationIncomeAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل RentalCompensationIncomeAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? RentalCompensationIncomeAccountId { get; set; }
    /// <summary>تأمينات عملاء التأجير (التزام): التأمين النقدي المستلم حتى خصمه أو رده؛ غير خاضع للضريبة.</summary>
    public string? RentalDepositsLiabilityAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل RentalDepositsLiabilityAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? RentalDepositsLiabilityAccountId { get; set; }

    // ---- الخياطة والتفصيل (إضافة tailoring) ----
    /// <summary>أعمال خياطة تحت التنفيذ (أصل): مواد المحل المصروفة للأمر وأجور مراحله حتى تسليم القطعة.</summary>
    public string? TailoringWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل TailoringWipAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? TailoringWipAccountId { get; set; }
    /// <summary>أجور خياطة محمّلة (مصروف دائن): مقابل الأجور المحمّلة على الأوامر.</summary>
    public string? TailoringAbsorbedLaborAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل TailoringAbsorbedLaborAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? TailoringAbsorbedLaborAccountId { get; set; }
    /// <summary>تكلفة إيرادات الخياطة (مصروف): تكلفة القطع المسلّمة من تحت التنفيذ.</summary>
    public string? TailoringCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل TailoringCostOfRevenueAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? TailoringCostOfRevenueAccountId { get; set; }
    /// <summary>دفعات مقدمة من عملاء الخياطة (التزام): صافي فاتورة العربون حتى يُسترد عند التسليم؛ ليس إيراداً مكتسباً.</summary>
    public string? TailoringAdvancesReceivedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل TailoringAdvancesReceivedAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? TailoringAdvancesReceivedAccountId { get; set; }

    // فترة الإرجاع: أقصى عدد أيام بين تاريخ الفاتورة وتاريخ مرتجعها (فارغ = بلا حد). منع نهائي لكل مسارات الإرجاع.
    public int? SalesReturnPeriodDays { get; set; }
    public int? PurchaseReturnPeriodDays { get; set; }

    /// <summary>
    /// فصل المُعِد عن المعتمِد في المقاولات: من قدّم خطة التنفيذ أو أعدّ التقرير اليومي أو قدّمه لا يعتمده. معطّل افتراضياً (منشأة يعمل
    /// فيها شخص واحد)، ويُفعَّل من الإعدادات.
    /// </summary>
    public bool ConstructionSeparateApprover { get; set; }
    /// <summary>
    /// السماح بالتسعير الشامل للضريبة في فواتير المبيعات (معطّل افتراضياً). المعطّل يمنعه حتى المالك والمدير؛ والمفعّل يتيحه لهما،
    /// ولغيرهما بصلاحية «الفواتير: التسعير الشامل للضريبة» (غير ممنوحة افتراضياً لأي دور).
    /// </summary>
    public bool AllowSalesVatInclusivePricing { get; set; }
    /// <summary>
    /// سعر البيع في بطاقة الصنف شامل ضريبة القيمة المضافة (معطّل افتراضياً = السعر قبل الضريبة كما كان). يحدد معنى السعر المقترح للسطر
    /// وطريقة التسعير الافتراضية: المستند الشامل يأخذ السعر كما هو، وغير الشامل صافيه (<c>VatPricing.NetUnitPrice</c>)، ونقطة البيع
    /// تُسعَّر شاملة ما لم يكن في السلة صنف بضريبة انتقائية. مستقل عن <see cref="AllowSalesVatInclusivePricing"/>.
    /// </summary>
    public bool ItemPricesIncludeVat { get; set; }
    /// <summary>
    /// مقاس الطباعة الافتراضي لمستندات النظام المحاسبي (الفواتير والسندات): <c>a4</c> (الافتراضي)، أو <c>thermal</c> طابعة حرارية 80 ملم،
    /// أو <c>thermal58</c> حرارية 58 ملم. نافذة الطباعة تبدأ به ويبقى تغييره متاحاً لكل طباعة. القيم في <see cref="PrintFormats"/>.
    /// </summary>
    [System.ComponentModel.DataAnnotations.MaxLength(16)]
    public string DefaultPrintFormat { get; set; } = PrintFormats.A4;
    /// <summary>
    /// إدارة تسليم المبيعات: يُتاح «غير مسلّمة» في فاتورة البيع وبيان التسليم منها ومتابعة التوصيل. المعطّل = الفاتورة تصرف المخزون عند
    /// ترحيلها كما كان، ولا يُقبل «غير مسلّمة» جديدة ولا بيان من فاتورة (المستندات القائمة كما هي). لا يُعطَّل وفي الفواتير غير المسلّمة
    /// كمية متبقية. لا يمس دورة الاتفاقيات ولا البيانات المستقلة.
    /// </summary>
    public bool SalesDeliveryManagementEnabled { get; set; }
    /// <summary>إدارة استلام المشتريات (مستقلة عن التسليم): «غير مستلمة» في فاتورة الشراء وسند الاستلام منها، بالقواعد نفسها.</summary>
    public bool PurchaseReceiptManagementEnabled { get; set; }
    /// <summary>
    /// سياسة الرصيد السالب للخزينة عند الترحيل (<see cref="NegativeTreasuryPolicies"/>): يُرفض القيد الذي ينزل بحساب نقدية مشمول تحت الصفر
    /// أو يزيد سالبه. لا تشمل قيود العكس والإقفال والأرصدة الافتتاحية، ولا تمس أي قيد قائم.
    /// </summary>
    [System.ComponentModel.DataAnnotations.MaxLength(24)]
    public string NegativeTreasuryPolicy { get; set; } = NegativeTreasuryPolicies.ProhibitCashBoxes;
}

/// <summary>قيم <see cref="AccountingSettings.NegativeTreasuryPolicy"/>.</summary>
public static class NegativeTreasuryPolicies
{
    /// <summary>بلا منع (السلوك السابق).</summary>
    public const string Allow = "allow";
    /// <summary>الصناديق النقدية لا تنزل تحت الصفر؛ البنوك مسموح لها (سحب على المكشوف).</summary>
    public const string ProhibitCashBoxes = "prohibit_cash_boxes";
    /// <summary>الصناديق والبنوك معاً.</summary>
    public const string ProhibitAll = "prohibit_all";
    public static readonly IReadOnlySet<string> All = new HashSet<string> { Allow, ProhibitCashBoxes, ProhibitAll };
}

/// <summary>مقاسات الطباعة المقبولة لـ <see cref="AccountingSettings.DefaultPrintFormat"/>.</summary>
public static class PrintFormats
{
    public const string A4 = "a4";
    public const string Thermal = "thermal";
    public const string Thermal58 = "thermal58";
    public static readonly IReadOnlySet<string> All = new HashSet<string> { A4, Thermal, Thermal58 };
}
