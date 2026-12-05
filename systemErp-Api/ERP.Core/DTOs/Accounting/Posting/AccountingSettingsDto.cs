namespace ERP.Core.DTOs.Accounting;

/// <summary>
/// تحديث جزئي لإعدادات الحسابات: الحقل غير المرسَل (null) يبقى كما هو، والنص الفارغ "" يمسح الحساب فيعود لحسابه الافتراضي.
/// </summary>
public class SaveAccountingSettingsDto
{
    public InventorySystem? InventoryMethod { get; set; }
    /// <summary>بداية السنة المالية التي تسري منها الطريقة الجديدة؛ مطلوب لتغيير الطريقة بعد أول قيد.</summary>
    public DateTime? InventoryMethodEffectiveFrom { get; set; }

    public string? InventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryAccountId { get; set; }
    public string? CogsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (CogsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? CogsAccountId { get; set; }
    public string? InventoryShortageAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryShortageAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryShortageAccountId { get; set; }
    public string? InventorySurplusAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventorySurplusAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventorySurplusAccountId { get; set; }
    /// <summary>الحساب المقابل الافتراضي لفاتورة الصرف المخزني (فارغ = 532).</summary>
    public string? InventoryIssueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryIssueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryIssueAccountId { get; set; }
    /// <summary>الحساب المقابل الافتراضي لفاتورة الاستلام المخزني (فارغ = 424).</summary>
    public string? InventoryReceiptAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryReceiptAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryReceiptAccountId { get; set; }
    /// <summary>صرف لمشروع (فارغ = 517).</summary>
    public string? InventoryProjectIssueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryProjectIssueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryProjectIssueAccountId { get; set; }
    /// <summary>استلام رصيد افتتاحي (فارغ = 33).</summary>
    public string? InventoryOpeningReceiptAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryOpeningReceiptAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryOpeningReceiptAccountId { get; set; }
    public string? PurchasesAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (PurchasesAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? PurchasesAccountId { get; set; }
    public string? PurchaseReturnsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (PurchaseReturnsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? PurchaseReturnsAccountId { get; set; }
    public string? OpeningInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (OpeningInventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? OpeningInventoryAccountId { get; set; }
    public string? EndingInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (EndingInventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? EndingInventoryAccountId { get; set; }
    public string? SalesRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (SalesRevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? SalesRevenueAccountId { get; set; }
    public string? SalesReturnsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (SalesReturnsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? SalesReturnsAccountId { get; set; }
    public string? OutputVatAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (OutputVatAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? OutputVatAccountId { get; set; }
    public string? InputVatAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InputVatAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InputVatAccountId { get; set; }
    public string? OutputExciseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (OutputExciseAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? OutputExciseAccountId { get; set; }
    public string? ContractAdvancesReceivedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractAdvancesReceivedAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractAdvancesReceivedAccountId { get; set; }
    public string? ContractAdvancesPaidAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractAdvancesPaidAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractAdvancesPaidAccountId { get; set; }
    public string? ContractRetentionReceivableAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractRetentionReceivableAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractRetentionReceivableAccountId { get; set; }
    public string? ContractRetentionPayableAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractRetentionPayableAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractRetentionPayableAccountId { get; set; }
    public string? ContractPenaltiesExpenseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractPenaltiesExpenseAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractPenaltiesExpenseAccountId { get; set; }
    public string? ContractPenaltiesIncomeAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractPenaltiesIncomeAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractPenaltiesIncomeAccountId { get; set; }
    public string? ContractOtherDeductionsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractOtherDeductionsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractOtherDeductionsAccountId { get; set; }
    public string? ProjectMaterialsWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectMaterialsWipAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectMaterialsWipAccountId { get; set; }
    public string? ContractCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ContractCostOfRevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ContractCostOfRevenueAccountId { get; set; }
    public string? ProjectLaborCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectLaborCostAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectLaborCostAccountId { get; set; }
    public string? ProjectEquipmentCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectEquipmentCostAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectEquipmentCostAccountId { get; set; }
    public string? ProjectAbsorbedCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectAbsorbedCostAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectAbsorbedCostAccountId { get; set; }
    public string? ProjectRentedEquipmentCostAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectRentedEquipmentCostAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectRentedEquipmentCostAccountId { get; set; }
    public string? ProjectAccruedRentalAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectAccruedRentalAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectAccruedRentalAccountId { get; set; }
    public string? ProjectGoodsReceivedNotInvoicedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ProjectGoodsReceivedNotInvoicedAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ProjectGoodsReceivedNotInvoicedAccountId { get; set; }
    public string? WorkshopWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (WorkshopWipAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? WorkshopWipAccountId { get; set; }
    public string? WorkshopAbsorbedLaborAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (WorkshopAbsorbedLaborAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? WorkshopAbsorbedLaborAccountId { get; set; }
    public string? WorkshopCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (WorkshopCostOfRevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? WorkshopCostOfRevenueAccountId { get; set; }
    public string? WorkshopWarrantyExpenseAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (WorkshopWarrantyExpenseAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? WorkshopWarrantyExpenseAccountId { get; set; }
    public string? RentalRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (RentalRevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? RentalRevenueAccountId { get; set; }
    public string? RentalCompensationIncomeAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (RentalCompensationIncomeAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? RentalCompensationIncomeAccountId { get; set; }
    public string? RentalDepositsLiabilityAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (RentalDepositsLiabilityAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? RentalDepositsLiabilityAccountId { get; set; }
    public string? TailoringWipAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (TailoringWipAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TailoringWipAccountId { get; set; }
    public string? TailoringAbsorbedLaborAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (TailoringAbsorbedLaborAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TailoringAbsorbedLaborAccountId { get; set; }
    public string? TailoringCostOfRevenueAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (TailoringCostOfRevenueAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TailoringCostOfRevenueAccountId { get; set; }
    public string? TailoringAdvancesReceivedAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (TailoringAdvancesReceivedAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TailoringAdvancesReceivedAccountId { get; set; }
    /// <summary>فترة إرجاع المبيعات بالأيام: null = بلا تغيير، 0 = بلا حد.</summary>
    public int? SalesReturnPeriodDays { get; set; }
    /// <summary>فترة إرجاع المشتريات بالأيام: null = بلا تغيير، 0 = بلا حد.</summary>
    public int? PurchaseReturnPeriodDays { get; set; }
    /// <summary>فصل المُعِد عن المعتمِد في المقاولات (خطة التنفيذ والتقارير اليومية): null = بلا تغيير.</summary>
    public bool? ConstructionSeparateApprover { get; set; }
    /// <summary>السماح بالتسعير الشامل للضريبة في المبيعات؛ فارغ = بلا تغيير.</summary>
    public bool? AllowSalesVatInclusivePricing { get; set; }
    /// <summary>سعر بطاقة الصنف شامل الضريبة؛ فارغ = بلا تغيير.</summary>
    public bool? ItemPricesIncludeVat { get; set; }
    /// <summary>مقاس الطباعة الافتراضي (a4 / thermal / thermal58)؛ فارغ = بلا تغيير.</summary>
    public string? DefaultPrintFormat { get; set; }
    /// <summary>إدارة تسليم المبيعات؛ فارغ = بلا تغيير. التعطيل يُرفض إن بقيت فواتير غير مسلّمة بكمية متبقية.</summary>
    public bool? SalesDeliveryManagementEnabled { get; set; }
    /// <summary>إدارة استلام المشتريات؛ فارغ = بلا تغيير. التعطيل يُرفض إن بقيت فواتير غير مستلمة بكمية متبقية.</summary>
    public bool? PurchaseReceiptManagementEnabled { get; set; }
    /// <summary>سياسة الرصيد السالب للخزينة (allow / prohibit_cash_boxes / prohibit_all)؛ فارغ = بلا تغيير.</summary>
    public string? NegativeTreasuryPolicy { get; set; }
}

public class AccountingSettingsDto : SaveAccountingSettingsDto
{
    public InventorySystem? PreviousInventoryMethod { get; set; }
    /// <summary>الحسابات الفعّالة بعد تطبيق الافتراضي على الفارغ (مفتاحها اسم الإعداد).</summary>
    public Dictionary<string, string?> EffectiveAccounts { get; set; } = new();
    /// <summary>تقرير تهيئة حسابات الجرد الدوري إن شُغّلت تلقائياً مع الحفظ (اختيار الدوري وحساباته ناقصة)؛ وإلا فارغ.</summary>
    public ContractAccountsSetupDto? PeriodicAccountsSetup { get; set; }
}

/// <summary>سياسة تسليم المبيعات واستلام المشتريات للمنشأة.</summary>
public class DeliveryPolicyDto
{
    public bool SalesDeliveryEnabled { get; set; }
    public bool PurchaseReceiptEnabled { get; set; }
}
