using System.Linq.Expressions;
using System.Reflection;
using ERP.Core.Contracts.Shared;
using ERP.Service.Services.Shared;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ERP.Service.Data;

/// <summary>
/// سياق قاعدة البيانات الوحيد للنظام. تُسجَّل كل كيانات ERP.Core (الوارثة من BaseEntity) تلقائياً،
/// ويُطبَّق عليها مرشّح المنشأة (Tenant) عالمياً، وتُضبط القيود والفهارس هنا في مكان واحد.
/// </summary>
public class ErpDbContext : DbContext
{
    private readonly ITenantContext _tenant;

    public ErpDbContext(DbContextOptions<ErpDbContext> options, ITenantContext tenant) : base(options)
    {
        _tenant = tenant;
    }

    /// <summary>للسياق الموجَّه بالمنشأة (<see cref="TenantErpDbContext"/>): النموذج نفسه بخيارات نوعه.</summary>
    protected ErpDbContext(DbContextOptions options, ITenantContext tenant) : base(options)
    {
        _tenant = tenant;
    }

    /// <summary>تُقرأ من نفس نسخة الـ DbContext لكل طلب حتى يُعاد تقييم مرشّح الاستعلام ولا يتجمّد على أول منشأة.</summary>
    public Guid CurrentTenantId => _tenant.TenantId ?? Guid.Empty;

    /// <summary>
    /// القاعدة المشتركة (الدليل): بيانات المنصة (الباقات، الوحدات، ربط القواعد) والقراءات العابرة للمنشآت
    /// (الدخول، تفرّد البريد والرقم الضريبي، لوحة المنصة، إشعار الدفع). هنا هي نفسها؛ السياق الموجَّه يعيد سياقاً مستقلاً عليها.
    /// </summary>
    public virtual ErpDbContext Catalog => this;

    /// <summary>نسخ سجلات الدليل بين القاعدتين: تُحفظ كما هي (المنشأة وتاريخ الإنشاء) بلا ختم جديد.</summary>
    internal bool PreserveStamps { get; set; }
    /// <summary>
    /// مزامنة بيع أوف لاين: البضاعة خرجت فعلاً وقُبض ثمنها، فلا يُرفض تسجيلها لنقص الرصيد (يُعلَّم للمراجعة بدل ذلك).
    /// يُفعَّل داخل معاملة المزامنة فقط ثم يُعاد.
    /// </summary>
    public bool PermitNegativeStock { get; set; }
    /// <summary>يُرفع إذا صار رصيد صنف سالباً أثناء PermitNegativeStock (لملاحظة المراجعة).</summary>
    public bool NegativeStockOccurred { get; set; }

    /// <summary>
    /// جذور الوراثة بنمط TPC (جدول فعلي مستقل لكل نوع مشتق، ولا جدول للجذر): المفتاح ومرشّح المنشأة على الجذر وحده،
    /// والاستعلام عن الجذر يجمع جداوله كلها. الفواتير: Invoice (المعارض) وجداول التجارة العامة الأربعة، وكذلك بنودها.
    /// </summary>
    private static readonly Type[] TpcRoots = { typeof(InvoiceBase), typeof(InvoiceItemBase) };
    private static readonly ValueConverter<ZatcaEnvironment, string> ZatcaEnvironmentConverter = new(
        value => value.ToString().ToLowerInvariant(),
        value => Enum.Parse<ZatcaEnvironment>(value, ignoreCase: true));

    /// <summary>مصادر لا يكون لمستندها إلا قيد فعّال واحد (فهرس فريد مرشَّح على JournalEntry).</summary>
    internal static readonly string[] SingleEntrySources =
    {
        "sales", "purchase", "sales_return", "purchase_return", "inventory_count", "stock_adjustment",
        Services.Accounting.PeriodicInventory.PeriodEndSource, Services.Accounting.PeriodicInventory.PeriodOpeningSource,
    };

    private static readonly Type[] EntityTypes = typeof(BaseEntity).Assembly.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(BaseEntity).IsAssignableFrom(t))
        .ToArray();

    private static bool IsTpcDerived(Type t) => TpcRoots.Any(root => root != t && root.IsAssignableFrom(t));

    // (تابع، مفتاح أجنبي، أساسي) - علاقات بدون خاصية ملاحة تحتاج قيداً صريحاً في قاعدة البيانات.
    private static readonly (Type Dependent, string Fk, Type Principal)[] References =
    {
        (typeof(CarModel), nameof(CarModel.BrandId), typeof(CarBrand)),
        (typeof(CarTrim), nameof(CarTrim.ModelId), typeof(CarModel)),
        (typeof(CarYearModel), nameof(CarYearModel.TrimId), typeof(CarTrim)),
        (typeof(CarSalesContract), nameof(CarSalesContract.VehicleId), typeof(Vehicle)),
        (typeof(CarProcurementOrder), nameof(CarProcurementOrder.SupplierId), typeof(Supplier)),
        (typeof(CustomerLoyalty), nameof(CustomerLoyalty.CustomerId), typeof(Customer)),
        (typeof(PosTransaction), nameof(PosTransaction.ShiftId), typeof(PosShift)),
        (typeof(PosShift), nameof(PosShift.CashierId), typeof(User)),
        (typeof(CardTerminalPayment), nameof(CardTerminalPayment.ShiftId), typeof(PosShift)),
        (typeof(PosSalesReturn), nameof(PosSalesReturn.OriginalTransactionId), typeof(PosTransaction)),
        (typeof(AppNotification), nameof(AppNotification.RecipientUserId), typeof(User)),
        (typeof(ApprovalRequest), nameof(ApprovalRequest.PolicyId), typeof(ApprovalPolicy)),
        (typeof(ApprovalRequest), nameof(ApprovalRequest.RequesterUserId), typeof(User)),
        (typeof(ApprovalHistoryItem), nameof(ApprovalHistoryItem.ApproverUserId), typeof(User)),
        (typeof(FixedAsset), nameof(FixedAsset.AssetAccountId), typeof(Account)),
        (typeof(FixedAsset), nameof(FixedAsset.AccumulatedDepreciationAccountId), typeof(Account)),
        (typeof(FixedAsset), nameof(FixedAsset.DepreciationExpenseAccountId), typeof(Account)),
        (typeof(FixedAsset), nameof(FixedAsset.CostCenterId), typeof(CostCenter)),
        (typeof(FixedAsset), nameof(FixedAsset.WarehouseId), typeof(Warehouse)),
        (typeof(FixedAssetDepreciation), nameof(FixedAssetDepreciation.FixedAssetId), typeof(FixedAsset)),
        (typeof(FixedAssetDepreciation), nameof(FixedAssetDepreciation.CostCenterId), typeof(CostCenter)),
        (typeof(FixedAssetDepreciation), nameof(FixedAssetDepreciation.WarehouseId), typeof(Warehouse)),
        // VoucherAllocation.InvoiceId: الفاتورة في أحد جداول InvoiceBase (TPC)، فلا قيد قاعدة بيانات عليه؛ يُتحقق منه برمجياً.
        (typeof(PayrollLine), nameof(PayrollLine.EmployeeId), typeof(Employee)),
        (typeof(Employee), nameof(Employee.CostCenterId), typeof(CostCenter)),
        (typeof(CostCenter), nameof(CostCenter.ParentId), typeof(CostCenter)),
        (typeof(Employee), nameof(Employee.DepartmentId), typeof(Department)),
        (typeof(Employee), nameof(Employee.BranchId), typeof(Branch)),
        (typeof(Employee), nameof(Employee.ManagerEmployeeId), typeof(Employee)),
        (typeof(EmployeeDocument), nameof(EmployeeDocument.EmployeeId), typeof(Employee)),
        (typeof(EmployeeJobTransaction), nameof(EmployeeJobTransaction.EmployeeId), typeof(Employee)),
        (typeof(EmployeeCustody), nameof(EmployeeCustody.EmployeeId), typeof(Employee)),
        (typeof(EmployeeVehicleAssignment), nameof(EmployeeVehicleAssignment.EmployeeId), typeof(Employee)),
        (typeof(EmployeeCompensationHistory), nameof(EmployeeCompensationHistory.EmployeeId), typeof(Employee)),
        (typeof(LeaveRequest), nameof(LeaveRequest.EmployeeId), typeof(Employee)),
        (typeof(LeaveRequest), nameof(LeaveRequest.LeaveTypeId), typeof(LeaveType)),
        (typeof(LeaveAttachment), nameof(LeaveAttachment.LeaveRequestId), typeof(LeaveRequest)),
        (typeof(Employee), nameof(Employee.UserId), typeof(User)),
        (typeof(UserInvite), nameof(UserInvite.UserId), typeof(User)),
        (typeof(ZatcaUnit), nameof(ZatcaUnit.UserId), typeof(User)),
        (typeof(AttendanceRecord), nameof(AttendanceRecord.EmployeeId), typeof(Employee)),
        (typeof(EmployeeLoan), nameof(EmployeeLoan.EmployeeId), typeof(Employee)),
        (typeof(EmployeeLoanRepayment), nameof(EmployeeLoanRepayment.EmployeeLoanId), typeof(EmployeeLoan)),
        (typeof(EndOfServiceSettlement), nameof(EndOfServiceSettlement.EmployeeId), typeof(Employee)),
        (typeof(WarehouseStock), nameof(WarehouseStock.ItemId), typeof(Product)),
        // الموقع يتبع فرعاً من نشاطه: الفرع الذي له مواقع لا يُحذف
        (typeof(Warehouse), nameof(Warehouse.BranchId), typeof(Branch)),
        (typeof(WarehouseStock), nameof(WarehouseStock.WarehouseId), typeof(Warehouse)),
        (typeof(ItemBatch), nameof(ItemBatch.ItemId), typeof(Product)),
        (typeof(BatchStock), nameof(BatchStock.ItemId), typeof(Product)),
        (typeof(BatchStock), nameof(BatchStock.ItemBatchId), typeof(ItemBatch)),
        (typeof(BatchStock), nameof(BatchStock.WarehouseId), typeof(Warehouse)),
        (typeof(StockMovementBatch), nameof(StockMovementBatch.StockMovementId), typeof(StockMovement)),
        (typeof(StockMovementBatch), nameof(StockMovementBatch.ItemBatchId), typeof(ItemBatch)),
        (typeof(StockTransfer), nameof(StockTransfer.FromWarehouseId), typeof(Warehouse)),
        (typeof(StockTransfer), nameof(StockTransfer.ToWarehouseId), typeof(Warehouse)),
        (typeof(StockTransferItem), nameof(StockTransferItem.ItemId), typeof(Product)),
        (typeof(InvoiceBase), nameof(InvoiceBase.WarehouseId), typeof(Warehouse)),
        // موقع كل سطر (الفارغ = موقع المستند)
        (typeof(InvoiceItemBase), nameof(InvoiceItemBase.WarehouseId), typeof(Warehouse)),
        (typeof(QuotationItem), nameof(QuotationItem.WarehouseId), typeof(Warehouse)),
        (typeof(CommercialOrderItem), nameof(CommercialOrderItem.WarehouseId), typeof(Warehouse)),
        (typeof(DeliveryNoteItem), nameof(DeliveryNoteItem.WarehouseId), typeof(Warehouse)),
        (typeof(PosInvoiceSettings), nameof(PosInvoiceSettings.WarehouseId), typeof(Warehouse)),
        (typeof(PasswordResetOtp), nameof(PasswordResetOtp.UserId), typeof(User)),
        (typeof(InventoryCountApproval), nameof(InventoryCountApproval.InventoryCountId), typeof(InventoryCount)),
        (typeof(AdditionalChargeLine), nameof(AdditionalChargeLine.ExpenseTypeId), typeof(ExpenseType)),
        (typeof(AdditionalChargeLine), nameof(AdditionalChargeLine.SupplierId), typeof(Supplier)),
        (typeof(AdditionalChargeAllocation), nameof(AdditionalChargeAllocation.VehicleId), typeof(Vehicle)),
        (typeof(LandedCostVoucher), nameof(LandedCostVoucher.SupplierId), typeof(Supplier)),
        (typeof(LandedCostVoucher), nameof(LandedCostVoucher.ProcurementOrderId), typeof(CarProcurementOrder)),
        (typeof(LandedCostVoucherLine), nameof(LandedCostVoucherLine.ExpenseTypeId), typeof(ExpenseType)),
        (typeof(LandedCostVoucherAllocation), nameof(LandedCostVoucherAllocation.VehicleId), typeof(Vehicle)),
        (typeof(VehicleReservation), nameof(VehicleReservation.VehicleId), typeof(Vehicle)),
        (typeof(VehicleReservation), nameof(VehicleReservation.CustomerId), typeof(Customer)),
        (typeof(TammOperation), nameof(TammOperation.VehicleId), typeof(Vehicle)),
        (typeof(VehicleCostAdjustment), nameof(VehicleCostAdjustment.VehicleId), typeof(Vehicle)),
        (typeof(PrepaidExpense), nameof(PrepaidExpense.ExpenseTypeId), typeof(ExpenseType)),
        (typeof(PrepaidExpense), nameof(PrepaidExpense.SupplierId), typeof(Supplier)),
        (typeof(ImportCostAdvance), nameof(ImportCostAdvance.ProcurementOrderId), typeof(CarProcurementOrder)),
        (typeof(ImportCostAdvance), nameof(ImportCostAdvance.ExpenseTypeId), typeof(ExpenseType)),
        (typeof(ImportCostAdvance), nameof(ImportCostAdvance.SupplierId), typeof(Supplier)),
        (typeof(LandedCostVoucherLine), nameof(LandedCostVoucherLine.ImportCostAdvanceId), typeof(ImportCostAdvance)),
        (typeof(PurchaseLandedCost), nameof(PurchaseLandedCost.SupplierId), typeof(Supplier)),
        (typeof(PurchaseLandedCostLine), nameof(PurchaseLandedCostLine.ExpenseTypeId), typeof(PurchaseExpenseType)),
        (typeof(PurchaseLandedCostAllocation), nameof(PurchaseLandedCostAllocation.ItemId), typeof(Product)),
        // تصحيح فاتورة المشتريات: الأصل والتكميلية في جدول PurchaseInvoice وحده، وسطره على سطر الأصل؛ لا يُحذف ما صُحِّح
        (typeof(PurchaseInvoiceCorrection), nameof(PurchaseInvoiceCorrection.OriginalInvoiceId), typeof(PurchaseInvoice)),
        (typeof(PurchaseInvoiceCorrection), nameof(PurchaseInvoiceCorrection.SupplementaryInvoiceId), typeof(PurchaseInvoice)),
        (typeof(PurchaseInvoiceCorrection), nameof(PurchaseInvoiceCorrection.SupplierId), typeof(Supplier)),
        (typeof(PurchaseInvoiceCorrectionLine), nameof(PurchaseInvoiceCorrectionLine.OriginalLineId), typeof(PurchaseInvoiceItem)),
        (typeof(PurchaseInvoiceCorrectionLine), nameof(PurchaseInvoiceCorrectionLine.ItemId), typeof(Product)),
        // PurchaseLandedCostInvoice.InvoiceId وAllocation.InvoiceId: فاتورة في جدول PurchaseInvoice (TPC) أو فاتورة استلام مخزني (SourceType)، فلا قيد قاعدة بيانات عليه.
        (typeof(ContractApproval), nameof(ContractApproval.ContractId), typeof(CommercialContract)),
        (typeof(ContractStatusLog), nameof(ContractStatusLog.ContractId), typeof(CommercialContract)),
        (typeof(ContractInvoice), nameof(ContractInvoice.ContractId), typeof(CommercialContract)),
        (typeof(ContractAttachment), nameof(ContractAttachment.ContractId), typeof(CommercialContract)),
        (typeof(ContractCertificate), nameof(ContractCertificate.ContractId), typeof(CommercialContract)),
        // أمر التغيير على العقد، وسطره على البند القائم: البند لا يُحذف بعد أن ورد في أمر (البند الجديد مرجعه بلا قيد)
        (typeof(ContractVariation), nameof(ContractVariation.ContractId), typeof(CommercialContract)),
        (typeof(ContractTenderRevision), nameof(ContractTenderRevision.ContractId), typeof(CommercialContract)),
        // عقد مقاول الباطن على عقد المشروع: لا يُحذف مشروع له عقود باطن (بند المشروع على سطر الباطن مرجع بلا قيد)
        (typeof(CommercialContract), nameof(CommercialContract.ParentContractId), typeof(CommercialContract)),
        (typeof(ContractVariationLine), nameof(ContractVariationLine.ContractItemId), typeof(CommercialContractItem)),
        (typeof(ProjectMaterialPlan), nameof(ProjectMaterialPlan.ContractId), typeof(CommercialContract)),
        (typeof(ProjectMaterialAdjustment), nameof(ProjectMaterialAdjustment.ContractId), typeof(CommercialContract)),
        (typeof(ProjectMaterialAdjustmentLine), nameof(ProjectMaterialAdjustmentLine.ResourceId), typeof(ConstructionResource)),
        // الاحتياج يشير للعقد وللصنف: لا يُحذف عقد أو صنف له احتياجات
        (typeof(ProjectMaterialRequirement), nameof(ProjectMaterialRequirement.ContractId), typeof(CommercialContract)),
        (typeof(ProjectMaterialRequirement), nameof(ProjectMaterialRequirement.ProductId), typeof(Product)),
        // مادة المكتبة في الاحتياج وفي استهلاك الموقع: لا تُحذف مادة عليها احتياج أو استهلاك
        (typeof(ProjectMaterialRequirement), nameof(ProjectMaterialRequirement.ResourceId), typeof(ConstructionResource)),
        (typeof(SiteMaterialUsage), nameof(SiteMaterialUsage.ResourceId), typeof(ConstructionResource)),
        // موارد المشروع وخطته وتقاريره اليومية على العقد؛ والمورد المستخدم في تقرير والمادة المستهلكة لا يُحذفان
        (typeof(ProjectResource), nameof(ProjectResource.ContractId), typeof(CommercialContract)),
        (typeof(ProjectDailyPlan), nameof(ProjectDailyPlan.ContractId), typeof(CommercialContract)),
        (typeof(SiteDailyReport), nameof(SiteDailyReport.ContractId), typeof(CommercialContract)),
        (typeof(SiteResourceUsage), nameof(SiteResourceUsage.ProjectResourceId), typeof(ProjectResource)),
        // استحقاق إيجار المعدات المستأجرة: لا يُحذف تقرير أو مورد أو مؤجر أو مركز عليه استحقاق، ولا استحقاق له حركات
        (typeof(SiteRentalAccrual), nameof(SiteRentalAccrual.ReportId), typeof(SiteDailyReport)),
        (typeof(SiteRentalAccrual), nameof(SiteRentalAccrual.ProjectResourceId), typeof(ProjectResource)),
        (typeof(SiteRentalAccrual), nameof(SiteRentalAccrual.SupplierId), typeof(Supplier)),
        (typeof(SiteRentalAccrual), nameof(SiteRentalAccrual.ContractId), typeof(CommercialContract)),
        (typeof(SiteRentalAccrual), nameof(SiteRentalAccrual.CostCenterId), typeof(CostCenter)),
        (typeof(SiteRentalAccrualMovement), nameof(SiteRentalAccrualMovement.AccrualId), typeof(SiteRentalAccrual)),
        (typeof(SiteMaterialUsage), nameof(SiteMaterialUsage.ProductId), typeof(Product)),
        // سطر المستخلص يشير لبند جدول الكميات: البند لا يُحذف بعد أن قيس عليه (البنود تُعدَّل في المسودة فقط، قبل أي مستخلص)
        (typeof(ContractCertificateLine), nameof(ContractCertificateLine.ContractItemId), typeof(CommercialContractItem)),
        // مستندات بند المستخلص: على المستخلص والبند والعقد، فلا يُحذف أي منها وعليه مستندات مؤرشفة
        (typeof(ContractCertificateItemAttachment), nameof(ContractCertificateItemAttachment.CertificateId), typeof(ContractCertificate)),
        (typeof(ContractCertificateItemAttachment), nameof(ContractCertificateItemAttachment.ContractItemId), typeof(CommercialContractItem)),
        (typeof(ContractCertificateItemAttachment), nameof(ContractCertificateItemAttachment.ContractId), typeof(CommercialContract)),
        // مستندات بند التقرير اليومي: تُحذف صراحة مع مسودة التقرير أو العقد، ولا يُحذف بند عليه مستندات
        (typeof(SiteReportItemAttachment), nameof(SiteReportItemAttachment.ReportId), typeof(SiteDailyReport)),
        (typeof(SiteReportItemAttachment), nameof(SiteReportItemAttachment.ContractItemId), typeof(CommercialContractItem)),
        (typeof(SiteReportItemAttachment), nameof(SiteReportItemAttachment.ContractId), typeof(CommercialContract)),
        (typeof(ConstructionResource), nameof(ConstructionResource.ProductId), typeof(Product)),
        (typeof(ConstructionResource), nameof(ConstructionResource.HrDepartmentId), typeof(Department)),
        (typeof(ConstructionResource), nameof(ConstructionResource.SupplierId), typeof(Supplier)),
        // سجل التكلفة: يُحذف صراحة مع مورده غير المستخدم وحده (حارس الحفظ)
        (typeof(ConstructionResourceCost), nameof(ConstructionResourceCost.ResourceId), typeof(ConstructionResource)),
        // مكوّن المورد المركّب يشير لمورد آخر: المورد الداخل في مركّب لا يُحذف (والمركّب يحذف مكوناته معه)
        (typeof(ConstructionResourceComponent), nameof(ConstructionResourceComponent.ComponentResourceId), typeof(ConstructionResource)),
        (typeof(WorkItemComponent), nameof(WorkItemComponent.ResourceId), typeof(ConstructionResource)),
        // مكونات الصنف: المالك والمكوّن صنفان؛ الصنف الداخل في مكونات غيره لا يُحذف (والمالك يحذف مكوناته صراحة)
        (typeof(ProductComponent), nameof(ProductComponent.ProductId), typeof(Product)),
        (typeof(ProductComponent), nameof(ProductComponent.ComponentProductId), typeof(Product)),
        // مستند التصنيع: المنتج ومواده لا تُحذف بعد دخولها مستنداً
        (typeof(ProductionOrder), nameof(ProductionOrder.ProductId), typeof(Product)),
        (typeof(ProductionOrderLine), nameof(ProductionOrderLine.ComponentProductId), typeof(Product)),
        // فواتير الصرف والاستلام المخزني: الصنف لا يُحذف بعد دخوله مستنداً
        (typeof(InventoryVoucherLine), nameof(InventoryVoucherLine.ItemId), typeof(Product)),
        // بند المكتبة المرتبط بصنف خدمي يبيعه في كل الوحدات
        (typeof(WorkItem), nameof(WorkItem.ProductId), typeof(Product)),
        // صرف مواد المشروع وطلب شراء المشروع: لا يُحذف عقد أو صنف عليه صرف أو طلب
        (typeof(ProjectMaterialIssue), nameof(ProjectMaterialIssue.ContractId), typeof(CommercialContract)),
        (typeof(ProjectMaterialIssueLine), nameof(ProjectMaterialIssueLine.ProductId), typeof(Product)),
        (typeof(MaterialRequisition), nameof(MaterialRequisition.ContractId), typeof(CommercialContract)),
        // مواد المستخلص تشير لسطر إذن التسليم: لا يُحذف سطر اختير في مستخلص (المرحّل لا يُحذف أصلاً، والإلغاء يُمنع ما دام مختاراً)
        (typeof(ContractCertificateMaterial), nameof(ContractCertificateMaterial.IssueLineId), typeof(ProjectMaterialIssueLine)),
        // دليل المستخلص على بند جدول الكميات؛ التقرير وسطر الإنجاز مرجعان بلا قيد (لقطة تبقى بعد إعادة بناء أسطر التقرير)
        (typeof(ContractCertificateEvidence), nameof(ContractCertificateEvidence.ContractItemId), typeof(CommercialContractItem)),
        // المعدات: الأصل الثابت والمؤجر والمركز لا تُحذف وعليها معدة؛ والمعدة لا تُحذف وعليها إسناد أو سجل أو صيانة أو إيجار
        (typeof(Equipment), nameof(Equipment.FixedAssetId), typeof(FixedAsset)),
        (typeof(Equipment), nameof(Equipment.SupplierId), typeof(Supplier)),
        (typeof(Equipment), nameof(Equipment.CostCenterId), typeof(CostCenter)),
        (typeof(EquipmentAssignment), nameof(EquipmentAssignment.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentAssignment), nameof(EquipmentAssignment.ContractId), typeof(CommercialContract)),
        (typeof(EquipmentAssignment), nameof(EquipmentAssignment.ProjectResourceId), typeof(ProjectResource)),
        (typeof(EquipmentAssignment), nameof(EquipmentAssignment.OperatorEmployeeId), typeof(Employee)),
        (typeof(EquipmentLog), nameof(EquipmentLog.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentMaintenanceOrder), nameof(EquipmentMaintenanceOrder.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentMaintenanceOrder), nameof(EquipmentMaintenanceOrder.WarehouseId), typeof(Warehouse)),
        (typeof(EquipmentMaintenancePart), nameof(EquipmentMaintenancePart.ProductId), typeof(Product)),
        (typeof(EquipmentRentalContract), nameof(EquipmentRentalContract.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentDepreciationAllocation), nameof(EquipmentDepreciationAllocation.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentDepreciationAllocation), nameof(EquipmentDepreciationAllocation.FixedAssetId), typeof(FixedAsset)),
        (typeof(EquipmentDepreciationAllocation), nameof(EquipmentDepreciationAllocation.ContractId), typeof(CommercialContract)),
        (typeof(EquipmentRentalContract), nameof(EquipmentRentalContract.SupplierId), typeof(Supplier)),
        // تسعيرة إيراد المعدة: لا تُحذف معدة أو عقد أو بند عليه تسعيرة
        (typeof(EquipmentRevenueRate), nameof(EquipmentRevenueRate.EquipmentId), typeof(Equipment)),
        (typeof(EquipmentRevenueRate), nameof(EquipmentRevenueRate.ContractId), typeof(CommercialContract)),
        (typeof(EquipmentRevenueRate), nameof(EquipmentRevenueRate.ContractItemId), typeof(CommercialContractItem)),
        // ContractInvoice.InvoiceId: الفاتورة في أحد جداول InvoiceBase (TPC)، فلا قيد قاعدة بيانات عليه.

        // ---- الأطراف (PartyId يُوزَّع على CustomerId/SupplierId عند الحفظ - انظر IPartyDocument) ----
        (typeof(InvoiceBase), nameof(InvoiceBase.CustomerId), typeof(Customer)),
        (typeof(InvoiceBase), nameof(InvoiceBase.SupplierId), typeof(Supplier)),
        (typeof(Quotation), nameof(Quotation.CustomerId), typeof(Customer)),
        (typeof(Quotation), nameof(Quotation.SupplierId), typeof(Supplier)),
        (typeof(CommercialOrder), nameof(CommercialOrder.CustomerId), typeof(Customer)),
        (typeof(CommercialOrder), nameof(CommercialOrder.SupplierId), typeof(Supplier)),
        (typeof(Agreement), nameof(Agreement.CustomerId), typeof(Customer)),
        (typeof(Agreement), nameof(Agreement.SupplierId), typeof(Supplier)),
        (typeof(CommercialContract), nameof(CommercialContract.CustomerId), typeof(Customer)),
        (typeof(CommercialContract), nameof(CommercialContract.SupplierId), typeof(Supplier)),
        (typeof(DeliveryNote), nameof(DeliveryNote.CustomerId), typeof(Customer)),
        (typeof(DeliveryNote), nameof(DeliveryNote.SupplierId), typeof(Supplier)),
        (typeof(MaterialRequisition), nameof(MaterialRequisition.SupplierId), typeof(Supplier)),
        (typeof(CarSalesContract), nameof(CarSalesContract.CustomerId), typeof(Customer)),
        (typeof(PosTransaction), nameof(PosTransaction.CustomerId), typeof(Customer)),
        (typeof(PosSalesReturn), nameof(PosSalesReturn.CustomerId), typeof(Customer)),
        (typeof(PosHeldCart), nameof(PosHeldCart.CustomerId), typeof(Customer)),

        // ---- الأصناف ----
        (typeof(InvoiceItemBase), nameof(InvoiceItemBase.ProductId), typeof(Product)),
        (typeof(QuotationItem), nameof(QuotationItem.ItemId), typeof(Product)),
        (typeof(CommercialOrderItem), nameof(CommercialOrderItem.ItemId), typeof(Product)),
        (typeof(AgreementItem), nameof(AgreementItem.ItemId), typeof(Product)),
        (typeof(MaterialRequisitionItem), nameof(MaterialRequisitionItem.ItemId), typeof(Product)),
        (typeof(CommercialContractItem), nameof(CommercialContractItem.ItemId), typeof(Product)),
        (typeof(PosTransactionItem), nameof(PosTransactionItem.ItemId), typeof(Product)),
        (typeof(PosSalesReturnItem), nameof(PosSalesReturnItem.ItemId), typeof(Product)),
        (typeof(PosHeldCartItem), nameof(PosHeldCartItem.ItemId), typeof(Product)),
        (typeof(PosOffer), nameof(PosOffer.TargetItemId), typeof(Product)),
        (typeof(PosOffer), nameof(PosOffer.TargetCategoryId), typeof(ProductCategory)),
        (typeof(StockMovement), nameof(StockMovement.ItemId), typeof(Product)),
        (typeof(StockMovement), nameof(StockMovement.WarehouseId), typeof(Warehouse)),
        (typeof(MaterialRequisition), nameof(MaterialRequisition.WarehouseId), typeof(Warehouse)),

        // ---- المستندات المصدر (المراجع إلى فواتير التجارة العامة بلا قيد: الفاتورة في أحد جداول InvoiceBase - TPC) ----
        (typeof(CommercialOrder), nameof(CommercialOrder.AgreementId), typeof(Agreement)),
        (typeof(DeliveryNote), nameof(DeliveryNote.ContractId), typeof(CommercialContract)),
        (typeof(DeliveryReturnNote), nameof(DeliveryReturnNote.DeliveryNoteId), typeof(DeliveryNote)),
        (typeof(DeliveryReturnNote), nameof(DeliveryReturnNote.ContractId), typeof(CommercialContract)),
        (typeof(PosSalesReturn), nameof(PosSalesReturn.ShiftId), typeof(PosShift)),
        (typeof(PosCashMovement), nameof(PosCashMovement.ShiftId), typeof(PosShift)),
        (typeof(OnlinePayment), nameof(OnlinePayment.VoucherId), typeof(Voucher)),

        // ---- القيود ومراكز التكلفة ----
        (typeof(InvoiceBase), nameof(InvoiceBase.JournalEntryId), typeof(JournalEntry)),
        (typeof(InvoiceBase), nameof(InvoiceBase.CostCenterId), typeof(CostCenter)),
        (typeof(InvoiceBase), nameof(InvoiceBase.SellerEmployeeId), typeof(Employee)), // بائع فاتورة البيع: لا يُحذف موظف منسوبة إليه فواتير
        (typeof(InvoiceItemBase), nameof(InvoiceItemBase.CostCenterId), typeof(CostCenter)),
        (typeof(QuotationItem), nameof(QuotationItem.CostCenterId), typeof(CostCenter)),
        (typeof(CommercialOrderItem), nameof(CommercialOrderItem.CostCenterId), typeof(CostCenter)),
        (typeof(DeliveryNoteItem), nameof(DeliveryNoteItem.CostCenterId), typeof(CostCenter)),
        (typeof(Voucher), nameof(Voucher.JournalEntryId), typeof(JournalEntry)),
        (typeof(PosCashMovement), nameof(PosCashMovement.JournalEntryId), typeof(JournalEntry)),
        (typeof(PosShift), nameof(PosShift.VarianceJournalEntryId), typeof(JournalEntry)),
        (typeof(JournalEntryLine), nameof(JournalEntryLine.CostCenterId), typeof(CostCenter)),
        (typeof(CommercialContract), nameof(CommercialContract.CostCenterId), typeof(CostCenter)),

        // ---- معرض السيارات (فواتيره في جدول Invoice وحده، فمراجعها إليه مقيّدة) ----
        (typeof(CarAgent), nameof(CarAgent.BrandId), typeof(CarBrand)),
        (typeof(CarModel), nameof(CarModel.AgentId), typeof(CarAgent)),
        (typeof(Vehicle), nameof(Vehicle.AgentId), typeof(CarAgent)),
        (typeof(Vehicle), nameof(Vehicle.BrandId), typeof(CarBrand)),
        (typeof(Vehicle), nameof(Vehicle.ModelId), typeof(CarModel)),
        (typeof(Vehicle), nameof(Vehicle.TrimId), typeof(CarTrim)),
        (typeof(Vehicle), nameof(Vehicle.YearId), typeof(CarYearModel)),
        (typeof(Vehicle), nameof(Vehicle.ProcurementOrderId), typeof(CarProcurementOrder)),
        (typeof(Vehicle), nameof(Vehicle.PurchaseInvoiceId), typeof(Invoice)),
        (typeof(InvoiceVehicleLine), nameof(InvoiceVehicleLine.BrandId), typeof(CarBrand)),
        (typeof(InvoiceVehicleLine), nameof(InvoiceVehicleLine.ModelId), typeof(CarModel)),
        (typeof(InvoiceVehicleLine), nameof(InvoiceVehicleLine.TrimId), typeof(CarTrim)),
        (typeof(InvoiceVehicleLine), nameof(InvoiceVehicleLine.VehicleId), typeof(Vehicle)),
        (typeof(CarProcurementOrder), nameof(CarProcurementOrder.PurchaseInvoiceId), typeof(Invoice)),
        (typeof(CarProcurementOrderVin), nameof(CarProcurementOrderVin.ItemId), typeof(CarProcurementOrderItem)),
        (typeof(CarProcurementOrderVin), nameof(CarProcurementOrderVin.VehicleId), typeof(Vehicle)),
        (typeof(CarSalesContract), nameof(CarSalesContract.InvoiceId), typeof(Invoice)),
        (typeof(CarSalesContract), nameof(CarSalesContract.FinancingBankId), typeof(BankEntity)),

        // ---- المستخدمون وسير العمل والدعم ----
        (typeof(UserRolePermission), nameof(UserRolePermission.UserId), typeof(User)),
        (typeof(ApprovalPolicyStep), nameof(ApprovalPolicyStep.ApproverUserId), typeof(User)),
        (typeof(ApprovalRequest), nameof(ApprovalRequest.RequiredApproverUserId), typeof(User)),
        (typeof(AppNotification), nameof(AppNotification.ApprovalRequestId), typeof(ApprovalRequest)),
        (typeof(SupportTicket), nameof(SupportTicket.CreatedByUserId), typeof(User)),
        (typeof(SupportTicketReply), nameof(SupportTicketReply.AuthorUserId), typeof(User)),
        // تأجير المعدات للعملاء: الفئة وسعرها ومعداتها وحجوزاتها لا تُحذف ما دامت مستخدمة
        (typeof(RentalCategory), nameof(RentalCategory.ParentId), typeof(RentalCategory)),
        (typeof(RentalRate), nameof(RentalRate.CategoryId), typeof(RentalCategory)),
        (typeof(RentalRate), nameof(RentalRate.EquipmentId), typeof(Equipment)),
        (typeof(Equipment), nameof(Equipment.RentalCategoryId), typeof(RentalCategory)),
        (typeof(Equipment), nameof(Equipment.HomeWarehouseId), typeof(Warehouse)),
        (typeof(RentalBooking), nameof(RentalBooking.CustomerId), typeof(Customer)),
        (typeof(RentalBooking), nameof(RentalBooking.WarehouseId), typeof(Warehouse)),
        (typeof(RentalBookingLine), nameof(RentalBookingLine.EquipmentId), typeof(Equipment)),
        (typeof(RentalBookingLine), nameof(RentalBookingLine.CategoryId), typeof(RentalCategory)),
        (typeof(RentalContract), nameof(RentalContract.CustomerId), typeof(Customer)),
        (typeof(RentalContract), nameof(RentalContract.WarehouseId), typeof(Warehouse)),
        (typeof(RentalContract), nameof(RentalContract.BookingId), typeof(RentalBooking)),
        (typeof(RentalContract), nameof(RentalContract.ParentContractId), typeof(RentalContract)),
        (typeof(RentalContractLine), nameof(RentalContractLine.EquipmentId), typeof(Equipment)),
        (typeof(RentalContractLine), nameof(RentalContractLine.OperatorEmployeeId), typeof(Employee)),
        (typeof(RentalContractChange), nameof(RentalContractChange.ContractId), typeof(RentalContract)),
        (typeof(RentalContractChange), nameof(RentalContractChange.NewContractId), typeof(RentalContract)),
        (typeof(RentalHandover), nameof(RentalHandover.ContractId), typeof(RentalContract)),
        (typeof(RentalHandover), nameof(RentalHandover.WarehouseId), typeof(Warehouse)),
        (typeof(RentalHandoverLine), nameof(RentalHandoverLine.ContractLineId), typeof(RentalContractLine)),
        (typeof(RentalHandoverLine), nameof(RentalHandoverLine.EquipmentId), typeof(Equipment)),
        (typeof(RentalHandoverLine), nameof(RentalHandoverLine.CarriedFromLineId), typeof(RentalContractLine)),
        // R3a: الرسوم والفوترة (الفاتورة مرجع بلا مفتاح)
        (typeof(RentalCharge), nameof(RentalCharge.ContractId), typeof(RentalContract)),
        (typeof(RentalCharge), nameof(RentalCharge.LineId), typeof(RentalContractLine)),
        (typeof(RentalCharge), nameof(RentalCharge.ChargeTypeId), typeof(RentalChargeType)),
        (typeof(RentalCharge), nameof(RentalCharge.BillingId), typeof(RentalBilling)),
        (typeof(RentalBilling), nameof(RentalBilling.ContractId), typeof(RentalContract)),
        // T1: كشوف الساعات على العقد وسطره ومعدته، والمشغّل، والفوترة التي فوترتها
        (typeof(RentalTimesheet), nameof(RentalTimesheet.ContractId), typeof(RentalContract)),
        (typeof(RentalTimesheet), nameof(RentalTimesheet.LineId), typeof(RentalContractLine)),
        (typeof(RentalTimesheet), nameof(RentalTimesheet.EquipmentId), typeof(Equipment)),
        (typeof(RentalTimesheet), nameof(RentalTimesheet.OperatorEmployeeId), typeof(Employee)),
        (typeof(RentalTimesheet), nameof(RentalTimesheet.BillingId), typeof(RentalBilling)),
        (typeof(RentalBillingLine), nameof(RentalBillingLine.ContractLineId), typeof(RentalContractLine)),
        (typeof(RentalTransportJob), nameof(RentalTransportJob.ContractId), typeof(RentalContract)),
        (typeof(RentalTransportJob), nameof(RentalTransportJob.HandoverId), typeof(RentalHandover)),
        (typeof(RentalTransportJob), nameof(RentalTransportJob.DriverEmployeeId), typeof(Employee)),
        (typeof(RentalTransportJob), nameof(RentalTransportJob.TransportEquipmentId), typeof(Equipment)),
        (typeof(RentalTransportJob), nameof(RentalTransportJob.SupplierId), typeof(Supplier)),
        (typeof(RentalTransportJobLine), nameof(RentalTransportJobLine.ContractLineId), typeof(RentalContractLine)),
        (typeof(RentalTransportJobLine), nameof(RentalTransportJobLine.EquipmentId), typeof(Equipment)),
        // ورش السيارات (W1)
        (typeof(WorkshopSettings), nameof(WorkshopSettings.DefaultWarehouseId), typeof(Warehouse)),
        (typeof(WorkshopServiceDefinition), nameof(WorkshopServiceDefinition.ProductId), typeof(Product)),
        (typeof(ServiceVehicle), nameof(ServiceVehicle.CustomerId), typeof(Customer)),
        (typeof(ServiceVehicle), nameof(ServiceVehicle.ShowroomVehicleId), typeof(Vehicle)),
        (typeof(WorkshopReception), nameof(WorkshopReception.CustomerId), typeof(Customer)),
        (typeof(WorkshopReception), nameof(WorkshopReception.WarehouseId), typeof(Warehouse)),
        (typeof(WorkOrder), nameof(WorkOrder.ReceptionId), typeof(WorkshopReception)),
        (typeof(WorkOrder), nameof(WorkOrder.WarehouseId), typeof(Warehouse)),
        (typeof(WorkOrder), nameof(WorkOrder.CustomerId), typeof(Customer)),
        (typeof(WorkOrder), nameof(WorkOrder.VehicleId), typeof(ServiceVehicle)),
        (typeof(WorkOrder), nameof(WorkOrder.StageId), typeof(WorkshopStage)),
        (typeof(WorkOrder), nameof(WorkOrder.PauseReasonId), typeof(WorkshopPauseReason)),
        (typeof(WorkOrderStatusHistory), nameof(WorkOrderStatusHistory.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderStatusHistory), nameof(WorkOrderStatusHistory.StageId), typeof(WorkshopStage)),
        (typeof(WorkOrderStatusHistory), nameof(WorkOrderStatusHistory.PauseReasonId), typeof(WorkshopPauseReason)),
        // W2: الفحص (بنده لقطة بلا مفتاح لبند القالب، فتعديل القالب لا يمسه) والأسطر والتقديرات والاستثناء (المرفق مرجع بلا مفتاح)
        (typeof(WorkOrderInspection), nameof(WorkOrderInspection.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderInspection), nameof(WorkOrderInspection.TemplateId), typeof(InspectionTemplate)),
        (typeof(WorkOrderLine), nameof(WorkOrderLine.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderLine), nameof(WorkOrderLine.ServiceId), typeof(WorkshopServiceDefinition)),
        (typeof(WorkOrderLine), nameof(WorkOrderLine.ProductId), typeof(Product)),
        (typeof(WorkOrderLine), nameof(WorkOrderLine.ApprovedEstimateId), typeof(WorkOrderEstimate)),
        (typeof(WorkOrderLine), nameof(WorkOrderLine.SourceResultId), typeof(WorkOrderInspectionResult)),
        (typeof(WorkOrderEstimate), nameof(WorkOrderEstimate.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderEstimateLine), nameof(WorkOrderEstimateLine.LineId), typeof(WorkOrderLine)),
        (typeof(WorkOrderExecutionException), nameof(WorkOrderExecutionException.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderExecutionException), nameof(WorkOrderExecutionException.LineId), typeof(WorkOrderLine)),
        // W3: التنفيذ (القيود والحركات مراجع بلا مفتاح كبقية المستندات المرحّلة)، وطلب الشراء لأمر العمل (D7)
        (typeof(WorkOrderTimeLog), nameof(WorkOrderTimeLog.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderTimeLog), nameof(WorkOrderTimeLog.LineId), typeof(WorkOrderLine)),
        (typeof(WorkOrderTimeLog), nameof(WorkOrderTimeLog.EmployeeId), typeof(Employee)),
        (typeof(WorkOrderTimeLog), nameof(WorkOrderTimeLog.PauseReasonId), typeof(WorkshopPauseReason)),
        (typeof(WorkOrderPartReservation), nameof(WorkOrderPartReservation.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderPartReservation), nameof(WorkOrderPartReservation.LineId), typeof(WorkOrderLine)),
        (typeof(WorkOrderPartReservation), nameof(WorkOrderPartReservation.ProductId), typeof(Product)),
        (typeof(WorkOrderPartReservation), nameof(WorkOrderPartReservation.WarehouseId), typeof(Warehouse)),
        (typeof(WorkOrderPartIssue), nameof(WorkOrderPartIssue.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderPartIssue), nameof(WorkOrderPartIssue.LineId), typeof(WorkOrderLine)),
        (typeof(WorkOrderPartIssue), nameof(WorkOrderPartIssue.ProductId), typeof(Product)),
        (typeof(WorkOrderPartIssue), nameof(WorkOrderPartIssue.WarehouseId), typeof(Warehouse)),
        (typeof(WorkOrderPartIssue), nameof(WorkOrderPartIssue.ReturnOfId), typeof(WorkOrderPartIssue)),
        (typeof(WorkOrderExternalService), nameof(WorkOrderExternalService.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkOrderExternalService), nameof(WorkOrderExternalService.LineId), typeof(WorkOrderLine)),
        (typeof(WorkOrderExternalService), nameof(WorkOrderExternalService.SupplierId), typeof(Supplier)),
        (typeof(MaterialRequisition), nameof(MaterialRequisition.WorkOrderId), typeof(WorkOrder)),
        // W4: الضمان ومطالبته (الفاتورة وقيد التكلفة مراجع بلا مفتاح)
        (typeof(WorkOrder), nameof(WorkOrder.WarrantyId), typeof(WorkshopWarranty)),
        (typeof(WorkshopWarranty), nameof(WorkshopWarranty.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkshopWarranty), nameof(WorkshopWarranty.LineId), typeof(WorkOrderLine)),
        (typeof(WorkshopWarranty), nameof(WorkshopWarranty.VehicleId), typeof(ServiceVehicle)),
        (typeof(WorkshopWarranty), nameof(WorkshopWarranty.ClaimWorkOrderId), typeof(WorkOrder)),
        // ورش السيارات (التخطيط والمواعيد والمتابعة)
        (typeof(WorkshopBay), nameof(WorkshopBay.WarehouseId), typeof(Warehouse)),
        (typeof(ERP.Core.Models.Accounting.Projects.ProjectItem), nameof(ERP.Core.Models.Accounting.Projects.ProjectItem.ProductId), typeof(Product)), // صنف بند المشروع: لا يُحذف صنف مستعمل في بند
        (typeof(WorkOrder), nameof(WorkOrder.BayId), typeof(WorkshopBay)),
        (typeof(WorkOrder), nameof(WorkOrder.AssignedTechnicianId), typeof(Employee)),
        (typeof(WorkshopAppointment), nameof(WorkshopAppointment.CustomerId), typeof(Customer)),
        (typeof(WorkshopAppointment), nameof(WorkshopAppointment.VehicleId), typeof(ServiceVehicle)),
        (typeof(WorkshopAppointment), nameof(WorkshopAppointment.WarehouseId), typeof(Warehouse)),
        (typeof(WorkshopAppointment), nameof(WorkshopAppointment.BayId), typeof(WorkshopBay)),
        (typeof(WorkshopAppointment), nameof(WorkshopAppointment.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkshopFollowUp), nameof(WorkshopFollowUp.VehicleId), typeof(ServiceVehicle)),
        (typeof(WorkshopFollowUp), nameof(WorkshopFollowUp.CustomerId), typeof(Customer)),
        (typeof(WorkshopFollowUp), nameof(WorkshopFollowUp.WorkOrderId), typeof(WorkOrder)),
        (typeof(WorkshopFollowUp), nameof(WorkshopFollowUp.AppointmentId), typeof(WorkshopAppointment)),
        // الخياطة والتفصيل (المرحلة 1): الإعداد والقوالب وملفات العملاء ونسخ القياس
        (typeof(TailoringSettings), nameof(TailoringSettings.DefaultWarehouseId), typeof(Warehouse)),
        (typeof(TailoringGarmentType), nameof(TailoringGarmentType.ProductId), typeof(Product)),
        (typeof(TailoringMeasurementField), nameof(TailoringMeasurementField.GarmentTypeId), typeof(TailoringGarmentType)),
        (typeof(TailoringDesignOption), nameof(TailoringDesignOption.GarmentTypeId), typeof(TailoringGarmentType)),
        (typeof(TailoringDesignOptionValue), nameof(TailoringDesignOptionValue.OptionId), typeof(TailoringDesignOption)),
        (typeof(TailoringCustomerProfile), nameof(TailoringCustomerProfile.CustomerId), typeof(Customer)),
        (typeof(TailoringMeasurementProfile), nameof(TailoringMeasurementProfile.CustomerId), typeof(Customer)),
        (typeof(TailoringMeasurementProfile), nameof(TailoringMeasurementProfile.GarmentTypeId), typeof(TailoringGarmentType)),
        (typeof(TailoringMeasurementVersion), nameof(TailoringMeasurementVersion.ProfileId), typeof(TailoringMeasurementProfile)),
        (typeof(TailoringMeasurementVersion), nameof(TailoringMeasurementVersion.MeasuredByEmployeeId), typeof(Employee)),
        // الخياطة (المرحلة 2): الأمر بأسطره وقطعه وسجله؛ فاتورة الدفعة مرجع بلا قيد (TPC)
        (typeof(TailoringOrder), nameof(TailoringOrder.CustomerId), typeof(Customer)),
        (typeof(TailoringOrder), nameof(TailoringOrder.WarehouseId), typeof(Warehouse)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.GarmentTypeId), typeof(TailoringGarmentType)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.ProductId), typeof(Product)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.FabricProductId), typeof(Product)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.MeasurementProfileId), typeof(TailoringMeasurementProfile)),
        (typeof(TailoringOrderLine), nameof(TailoringOrderLine.MeasurementVersionId), typeof(TailoringMeasurementVersion)),
        (typeof(TailoringGarment), nameof(TailoringGarment.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringGarment), nameof(TailoringGarment.LineId), typeof(TailoringOrderLine)),
        (typeof(TailoringGarment), nameof(TailoringGarment.CurrentStageId), typeof(TailoringStage)),
        (typeof(TailoringGarment), nameof(TailoringGarment.AssignedEmployeeId), typeof(Employee)),
        (typeof(TailoringOrderStatusHistory), nameof(TailoringOrderStatusHistory.OrderId), typeof(TailoringOrder)),
        // الخياطة (المرحلة 3): سجل المراحل والبروفات والتعديلات
        (typeof(TailoringStageHistory), nameof(TailoringStageHistory.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringStageHistory), nameof(TailoringStageHistory.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringStageHistory), nameof(TailoringStageHistory.EmployeeId), typeof(Employee)),
        (typeof(TailoringFitting), nameof(TailoringFitting.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringFitting), nameof(TailoringFitting.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringModification), nameof(TailoringModification.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringModification), nameof(TailoringModification.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringModification), nameof(TailoringModification.FittingId), typeof(TailoringFitting)),
        (typeof(TailoringModification), nameof(TailoringModification.AssignedEmployeeId), typeof(Employee)),
        (typeof(TailoringMaterialIssue), nameof(TailoringMaterialIssue.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringMaterialIssue), nameof(TailoringMaterialIssue.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringMaterialIssue), nameof(TailoringMaterialIssue.ProductId), typeof(Product)),
        (typeof(TailoringMaterialIssue), nameof(TailoringMaterialIssue.WarehouseId), typeof(Warehouse)),
        (typeof(TailoringMaterialIssue), nameof(TailoringMaterialIssue.ReturnOfId), typeof(TailoringMaterialIssue)),
        (typeof(TailoringLaborEntry), nameof(TailoringLaborEntry.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringLaborEntry), nameof(TailoringLaborEntry.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringLaborEntry), nameof(TailoringLaborEntry.StageId), typeof(TailoringStage)),
        (typeof(TailoringLaborEntry), nameof(TailoringLaborEntry.EmployeeId), typeof(Employee)),
        (typeof(TailoringWorkerRate), nameof(TailoringWorkerRate.EmployeeId), typeof(Employee)),
        (typeof(TailoringWorkerRate), nameof(TailoringWorkerRate.StageId), typeof(TailoringStage)),
        (typeof(TailoringDelivery), nameof(TailoringDelivery.OrderId), typeof(TailoringOrder)),
        (typeof(TailoringGarment), nameof(TailoringGarment.DeliveryId), typeof(TailoringDelivery)),
        (typeof(TailoringDeliveryPiece), nameof(TailoringDeliveryPiece.DeliveryId), typeof(TailoringDelivery)),
        (typeof(TailoringDeliveryPiece), nameof(TailoringDeliveryPiece.GarmentId), typeof(TailoringGarment)),
        (typeof(TailoringDeliveryPiece), nameof(TailoringDeliveryPiece.LineId), typeof(TailoringOrderLine)),
        // التكلفة المعيارية لساعة الموظف (الورش والتأجير): الموظف الذي له سجل تكلفة لا يُحذف
        (typeof(EmployeeStandardCostRate), nameof(EmployeeStandardCostRate.EmployeeId), typeof(Employee)),
        // محتوى المرفق المشترك (مزود قاعدة البيانات): يُحذف صراحة مع سجله
        (typeof(DocumentAttachmentContent), nameof(DocumentAttachmentContent.AttachmentId), typeof(DocumentAttachment)),

        // عن قصد بلا مفتاح أجنبي:
        // - مراجع لفواتير التجارة العامة (TPC): InvoiceBase.OriginalInvoiceId، Quotation/CommercialOrder/MaterialRequisition.ConvertedInvoiceId،
        //   ContractMilestone.InvoiceId، DeliveryNote.InvoiceId، PosTransaction.InvoiceId، PosSalesReturn.OriginalInvoiceId/CreditNoteInvoiceId.
        // - مراجع متعددة الأنواع يحدّدها عمود آخر: InvoiceBase.ReferenceId، JournalEntry.ReferenceId/SourceReferenceId، StockMovement.SourceId،
        //   OnlinePayment.ReferenceId، ApprovalRequest.DocumentId، AppNotification.RelatedDocId، Account.LinkedEntityId،
        //   DocumentAttachment.OwnerId (نوعه في OwnerType).
        // - RentalBooking.ContractId (العقد المحوَّل إليه؛ العقد يحمل BookingId بقيد)، وRentalContractChange.LineId (سطر مسودة يُستبدل).
        // - DeliveryNoteItem/DeliveryReturnItem.ItemId (صنف أو بند عقد وصفي أو بند يدوي).
    };

    // فهارس فريدة على مستوى المنشأة (TenantId + الخاصية).
    private static readonly (Type Entity, string Property)[] UniquePerTenant =
    {
        (typeof(Customer), nameof(Customer.Code)),
        (typeof(Supplier), nameof(Supplier.Code)),
        (typeof(BankEntity), nameof(BankEntity.Code)),
        (typeof(Product), nameof(Product.Sku)),
        (typeof(ProductCategory), nameof(ProductCategory.Code)),
        (typeof(UnitOfMeasure), nameof(UnitOfMeasure.Code)),
        (typeof(PaymentMethodItem), nameof(PaymentMethodItem.Code)),
        (typeof(Currency), nameof(Currency.Code)),
        (typeof(Country), nameof(Country.Code)),
        (typeof(Warehouse), nameof(Warehouse.Code)),
        (typeof(Branch), nameof(Branch.Code)),
        (typeof(Account), nameof(Account.Code)),
        (typeof(CostCenter), nameof(CostCenter.Code)),
        (typeof(InvoiceBase), nameof(InvoiceBase.InvoiceNumber)), // فريد في كل جدول فواتير
        (typeof(JournalEntry), nameof(JournalEntry.EntryNumber)),
        (typeof(Voucher), nameof(Voucher.VoucherNumber)),
        (typeof(Quotation), nameof(Quotation.QuotationNumber)),
        (typeof(MaterialRequisition), nameof(MaterialRequisition.RequisitionNumber)),
        (typeof(CommercialOrder), nameof(CommercialOrder.OrderNumber)),
        (typeof(CommercialContract), nameof(CommercialContract.ContractNumber)),
        (typeof(ConstructionResource), nameof(ConstructionResource.Code)),
        (typeof(WorkItem), nameof(WorkItem.Code)),
        (typeof(ProductionOrder), nameof(ProductionOrder.OrderNumber)),
        (typeof(InventoryVoucher), nameof(InventoryVoucher.VoucherNumber)),
        (typeof(ProjectMaterialIssue), nameof(ProjectMaterialIssue.IssueNumber)),
        (typeof(Equipment), nameof(Equipment.Code)),
        (typeof(EquipmentMaintenanceOrder), nameof(EquipmentMaintenanceOrder.OrderNumber)),
        (typeof(EquipmentRentalContract), nameof(EquipmentRentalContract.ContractNumber)),
        (typeof(Agreement), nameof(Agreement.AgreementNumber)),
        (typeof(DeliveryNote), nameof(DeliveryNote.DeliveryNumber)),
        (typeof(DeliveryReturnNote), nameof(DeliveryReturnNote.ReturnNumber)),
        (typeof(PosSalesReturn), nameof(PosSalesReturn.ReturnNumber)),
        (typeof(CarProcurementOrder), nameof(CarProcurementOrder.OrderNumber)),
        (typeof(CarSalesContract), nameof(CarSalesContract.ContractNumber)),
        (typeof(Vehicle), nameof(Vehicle.ChassisNumber)),
        (typeof(PosShift), nameof(PosShift.ShiftNumber)),
        (typeof(PosTransaction), nameof(PosTransaction.InvoiceNumber)),
        (typeof(PosCoupon), nameof(PosCoupon.Code)),
        (typeof(CardTerminalPayment), nameof(CardTerminalPayment.Reference)),
        (typeof(InventoryCount), nameof(InventoryCount.CountNumber)),
        (typeof(StockTransfer), nameof(StockTransfer.TransferNumber)),
        (typeof(Employee), nameof(Employee.Code)),
        (typeof(Department), nameof(Department.Code)),
        (typeof(LeaveType), nameof(LeaveType.Code)),
        (typeof(LeaveRequest), nameof(LeaveRequest.RequestNumber)),
        (typeof(EmployeeLoan), nameof(EmployeeLoan.LoanNumber)),
        (typeof(EndOfServiceSettlement), nameof(EndOfServiceSettlement.SettlementNumber)),
        (typeof(PayrollRun), nameof(PayrollRun.RunNumber)),
        (typeof(InventoryCountApproval), nameof(InventoryCountApproval.ApprovalNumber)),
        (typeof(NumberSequence), nameof(NumberSequence.Key)),
        (typeof(ExpenseType), nameof(ExpenseType.Code)),
        (typeof(LandedCostVoucher), nameof(LandedCostVoucher.VoucherNumber)),
        (typeof(TammOperation), nameof(TammOperation.OperationNumber)),
        (typeof(VehicleCostAdjustment), nameof(VehicleCostAdjustment.AdjustmentNumber)),
        (typeof(PrepaidExpense), nameof(PrepaidExpense.Number)),
        (typeof(ImportCostAdvance), nameof(ImportCostAdvance.Number)),
        (typeof(PurchaseExpenseType), nameof(PurchaseExpenseType.Code)),
        (typeof(PurchaseLandedCost), nameof(PurchaseLandedCost.VoucherNumber)),
        (typeof(PurchaseInvoiceCorrection), nameof(PurchaseInvoiceCorrection.CorrectionNumber)),
        (typeof(User), nameof(User.Email)),
    };

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var root in TpcRoots)
            modelBuilder.Entity(root).UseTpcMappingStrategy();

        foreach (var type in TpcRoots.Concat(EntityTypes))
        {
            var entity = modelBuilder.Entity(type);
            if (IsTpcDerived(type)) continue; // يرث المفتاح والفهرس والمرشّح من جذره
            entity.HasKey(nameof(BaseEntity.Id));
            entity.HasIndex(nameof(BaseEntity.TenantId));
            typeof(ErpDbContext).GetMethod(FilterMethodFor(type), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(type).Invoke(this, new object[] { modelBuilder });

            // الخصائص المعقّدة (كائنات قيمة غير BaseEntity) تُخزَّن كأعمدة داخل جدول المالك.
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var pt = prop.PropertyType;
                if (pt.IsClass && pt != typeof(string) && pt.Namespace?.StartsWith("ERP.Core.Models") == true
                    && !typeof(BaseEntity).IsAssignableFrom(pt))
                    entity.OwnsOne(pt, prop.Name);
            }
        }

        // حلقة مفاتيح Data Protection (على مستوى المنصة): الجدول يُنشأ بهذه المهاجرات، ويُقرأ ويُكتب عبر
        // DataProtectionKeysDbContext على القاعدة المشتركة وحدها.
        DataProtectionKeysDbContext.Configure(modelBuilder, excludeFromMigrations: false);

        // كتالوج الباقات على مستوى المنصة (ليس تابعاً لمنشأة): بلا مرشّح منشأة، ويُزرع بالقيم الافتراضية.
        // معرّف الباقة رمز نصي (SubscriptionPlanId) يطابق Subscription.PlanType و OnlinePayment.PlanId.
        modelBuilder.Entity<PlanDefinition>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).ValueGeneratedNever();
            e.HasData(SubscriptionCatalog.Seed);
        });

        // رموز خصم الاشتراكات واستخداماتها (على مستوى المنصة، بلا مرشّح منشأة): تُقرأ وتُكتب على القاعدة المشتركة.
        modelBuilder.Entity<PromoCode>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Code).HasMaxLength(32).IsRequired();
            e.HasIndex(p => p.Code).IsUnique();
            e.Property(p => p.Description).HasMaxLength(300);
            e.Property(p => p.DiscountType).HasMaxLength(16).IsRequired();
            e.Property(p => p.Value).HasPrecision(18, 2);
            e.Property(p => p.PlanIds).HasMaxLength(1000);
        });
        modelBuilder.Entity<PromoCodeRedemption>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Code).HasMaxLength(32).IsRequired();
            e.Property(r => r.PlanId).HasMaxLength(64).IsRequired();
            e.Property(r => r.DiscountAmount).HasPrecision(18, 2);
            e.HasIndex(r => r.PromoCodeId);
            e.HasIndex(r => new { r.TenantId, r.PromoCodeId });
        });
        modelBuilder.Entity<ZatcaScheduledSubmission>(e =>
        {
            // الجدول أُنشئ بالجمع في الهجرة 20261112130000؛ الاسم الافتراضي (المفرد) يولّد إعادة تسمية لا داعي لها
            e.ToTable("ZatcaScheduledSubmissions");
            e.Property(job => job.Status).HasMaxLength(20).IsRequired();
            e.Property(job => job.LastMessage).HasMaxLength(2000);
            e.HasIndex(job => new { job.TenantId, job.InvoiceId, job.Status })
                .IsUnique()
                .HasFilter("[Status] IN ('scheduled', 'processing')");
            e.HasIndex(job => new { job.Status, job.ScheduledAtUtc });
        });

        // إعلانات المنصة للعملاء (على مستوى المنصة، بلا مرشّح منشأة): يديرها مدير المنصة على القاعدة المشتركة.
        modelBuilder.Entity<PlatformAnnouncement>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.TitleAr).HasMaxLength(200).IsRequired();
            e.Property(a => a.TitleEn).HasMaxLength(200);
            e.Property(a => a.BodyAr).HasMaxLength(2000).IsRequired();
            e.Property(a => a.BodyEn).HasMaxLength(2000);
            e.Property(a => a.BadgeAr).HasMaxLength(60);
            e.Property(a => a.BadgeEn).HasMaxLength(60);
            e.Property(a => a.CtaLabelAr).HasMaxLength(60);
            e.Property(a => a.CtaLabelEn).HasMaxLength(60);
            e.Property(a => a.CtaUrl).HasMaxLength(500);
            e.Property(a => a.Icon).HasMaxLength(40).IsRequired();
            e.Property(a => a.Style).HasMaxLength(16).IsRequired();
            e.Property(a => a.Display).HasMaxLength(16).IsRequired();
            e.Property(a => a.Audience).HasMaxLength(16).IsRequired();
            e.Property(a => a.Frequency).HasMaxLength(16).IsRequired();
            e.Property(a => a.PlanIds).HasMaxLength(1000);
            e.Property(a => a.TenantIds).HasMaxLength(4000);
            e.HasIndex(a => new { a.IsActive, a.StartsAt, a.EndsAt });
            // الإعلان الترويجي للفترة التجريبية كان ثابتاً في الواجهة؛ صار سجلاً يعدّله مدير المنصة أو يعطّله
            e.HasData(new PlatformAnnouncement
            {
                Id = new Guid("8f4b1c2e-6a3d-4e57-9b21-3c5d7e9f0a14"),
                TitleAr = "استفد من الفترة المجانية لتجربة نمو",
                TitleEn = "Try Numo during your free trial",
                BodyAr = "جرّب إدارة حساباتك وفواتيرك وتقاريرك في مكان واحد، واكتشف كيف يساعدك نمو على تنظيم أعمال منشأتك.",
                BodyEn = "Manage your accounts, invoices, and reports in one place. Discover how Numo can help organize your business.",
                BadgeAr = "اكتشف نمو", BadgeEn = "DISCOVER NUMO",
                CtaLabelAr = "اكتشف الباقات", CtaLabelEn = "Explore plans", CtaUrl = "/subscription",
                Icon = "campaign", Style = AnnouncementStyles.Promo, Display = AnnouncementDisplays.Popup,
                Audience = AnnouncementAudiences.Trial, Frequency = AnnouncementFrequencies.EveryLogin,
                IsActive = true, CreatedAt = new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc),
            });
        });

        modelBuilder.Entity<PlatformModuleDefinition>(e =>
        {
            e.HasKey(m => m.Key);
            e.Property(m => m.Key).HasMaxLength(64);
            e.Property(m => m.NameAr).HasMaxLength(200).IsRequired();
            e.Property(m => m.NameEn).HasMaxLength(200).IsRequired();
            e.HasIndex(m => m.Number).IsUnique();
            e.HasData(PlatformModules.Catalog);
        });

        // ربط المنشأة بقاعدتها المستقلة (على مستوى المنصة، بلا مرشّح منشأة): يُقرأ ويُكتب على القاعدة المشتركة وحدها.
        modelBuilder.Entity<TenantDatabase>(e =>
        {
            e.HasKey(d => d.TenantId);
            e.Property(d => d.TenantId).ValueGeneratedNever();
            e.Property(d => d.DatabaseName).HasMaxLength(128).IsRequired();
            e.Property(d => d.ConnectionStringEncrypted).IsRequired();
            e.Property(d => d.LastError).HasMaxLength(1000);
        });

        modelBuilder.Entity<PlatformSetting>(e =>
        {
            e.HasKey(s => s.Key);
            e.Property(s => s.Key).HasMaxLength(64);
            e.Property(s => s.Value).HasMaxLength(1000).IsRequired();
            e.Property(s => s.UpdatedBy).HasMaxLength(256);
        });

        // الأنشطة وقوالب الدليل (على مستوى المنصة، بلا مرشّح منشأة): مصدر مركزي يُقرأ من القاعدة المشتركة وحدها عند التأسيس.
        // تُزرع عند أول قراءة (ChartTemplateCatalog) لا في المهاجرة.
        modelBuilder.Entity<BusinessActivity>(e =>
        {
            e.ToTable("BusinessActivity");
            e.HasKey(a => a.Key);
            e.Property(a => a.Key).HasMaxLength(64);
            e.Property(a => a.NameAr).HasMaxLength(200).IsRequired();
            e.Property(a => a.NameEn).HasMaxLength(200).IsRequired();
            e.Property(a => a.DescriptionAr).HasMaxLength(500);
            e.Property(a => a.DescriptionEn).HasMaxLength(500);
            e.Property(a => a.ParentKey).HasMaxLength(64);
        });
        modelBuilder.Entity<ChartTemplate>(e =>
        {
            e.ToTable("ChartTemplate");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).ValueGeneratedNever();
            e.Property(t => t.Key).HasMaxLength(64).IsRequired();
            e.HasIndex(t => t.Key).IsUnique();
            e.Property(t => t.NameAr).HasMaxLength(200).IsRequired();
            e.Property(t => t.NameEn).HasMaxLength(200).IsRequired();
            e.Property(t => t.ActivityKey).HasMaxLength(64);
            e.Property(t => t.ModuleKey).HasMaxLength(64);
            e.Property(t => t.UpdatedBy).HasMaxLength(256);
            e.HasIndex(t => new { t.Kind, t.ActivityKey, t.ModuleKey });
            e.HasMany(t => t.Accounts).WithOne().HasForeignKey(a => a.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ChartTemplateAccount>(e =>
        {
            e.ToTable("ChartTemplateAccount");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).ValueGeneratedNever();
            e.Property(a => a.Code).HasMaxLength(32);
            e.Property(a => a.NameAr).HasMaxLength(200).IsRequired();
            e.Property(a => a.NameEn).HasMaxLength(200).IsRequired();
            e.Property(a => a.ParentCode).HasMaxLength(32);
            e.Property(a => a.SemanticKey).HasMaxLength(100);
            e.HasIndex(a => new { a.TemplateId, a.Code }).IsUnique().HasFilter("[Code] IS NOT NULL");
            e.HasIndex(a => new { a.TemplateId, a.SemanticKey }).IsUnique().HasFilter("[SemanticKey] IS NOT NULL");
        });

        // حالة تأسيس الدليل (سجل واحد للمنشأة) وربط المفاتيح الوظيفية العامة (مفتاح واحد لكل منشأة)
        modelBuilder.Entity<ChartProvisioning>(e =>
        {
            e.HasIndex(p => p.TenantId).IsUnique();
            e.Property(p => p.ActivityKey).HasMaxLength(64);
            e.Property(p => p.AppliedTemplates).HasMaxLength(2000).IsRequired();
            e.Property(p => p.AppliedModules).HasMaxLength(500).IsRequired();
            e.Property(p => p.LastError).HasMaxLength(1000);
        });
        modelBuilder.Entity<AccountMoveLog>(e =>
        {
            e.Property(l => l.OldCode).HasMaxLength(64).IsRequired();
            e.Property(l => l.NewCode).HasMaxLength(64).IsRequired();
            e.Property(l => l.MovedBy).HasMaxLength(256).IsRequired();
            e.Property(l => l.Reason).HasMaxLength(500);
            e.HasIndex(l => new { l.TenantId, l.AccountId });
        });
        modelBuilder.Entity<AccountRefMigrationIssue>(e =>
        {
            e.Property(i => i.TableName).HasMaxLength(128).IsRequired();
            e.Property(i => i.CodeColumn).HasMaxLength(128).IsRequired();
            e.Property(i => i.IdColumn).HasMaxLength(128).IsRequired();
            e.Property(i => i.AccountCode).HasMaxLength(200).IsRequired();
            e.Property(i => i.Reason).HasMaxLength(32).IsRequired();
            e.HasIndex(i => new { i.TenantId, i.TableName });
        });
        modelBuilder.Entity<AccountBinding>(e =>
        {
            e.Property(b => b.SemanticKey).HasMaxLength(100).IsRequired();
            e.HasIndex(b => new { b.TenantId, b.SemanticKey }).IsUnique();
        });
        modelBuilder.Entity<Tenant>().Property(t => t.ActivityKey).HasMaxLength(64);

        modelBuilder.Entity<ContractStageDefinition>(e =>
        {
            e.ToTable("ContractStageDefinition");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasMaxLength(64);
            e.Property(s => s.WorkflowType).HasMaxLength(64).IsRequired();
            e.Property(s => s.NameAr).HasMaxLength(200).IsRequired();
            e.Property(s => s.NameEn).HasMaxLength(200).IsRequired();
            e.Property(s => s.DescAr).HasMaxLength(1000).IsRequired();
            e.Property(s => s.DescEn).HasMaxLength(1000).IsRequired();
            e.Property(s => s.Icon).HasMaxLength(100).IsRequired();
            e.Property(s => s.BadgeColor).HasMaxLength(300).IsRequired();
            e.Property(s => s.HeaderColor).HasMaxLength(200).IsRequired();
            e.Property(s => s.AllowedActions).HasMaxLength(300).IsRequired();
            e.Property(s => s.ShortNameAr).HasMaxLength(50).IsRequired();
            e.Property(s => s.ShortNameEn).HasMaxLength(50).IsRequired();
            e.Property(s => s.Phase).HasMaxLength(20).IsRequired();
            e.HasIndex(s => new { s.WorkflowType, s.Number }).IsUnique();
            e.HasData(ContractStageCatalogSeed.All);
        });

        // انتقالات حالات العقد: كتالوج عام يُزرع مع الترحيل ويُعدَّل من قاعدة البيانات
        modelBuilder.Entity<ContractTransition>(e =>
        {
            e.ToTable("ContractTransition");
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).ValueGeneratedNever();
            e.Property(t => t.FromStatus).HasMaxLength(64).IsRequired();
            e.Property(t => t.ToStatus).HasMaxLength(64).IsRequired();
            e.Property(t => t.NameAr).HasMaxLength(200).IsRequired();
            e.Property(t => t.NameEn).HasMaxLength(200).IsRequired();
            e.Property(t => t.RequiredActions).HasMaxLength(200).IsRequired();
            e.Property(t => t.Condition).HasMaxLength(64);
            e.Property(t => t.Workflow).HasMaxLength(16);
            e.Property(t => t.Tone).HasMaxLength(16).IsRequired();
            e.HasIndex(t => new { t.FromStatus, t.ToStatus }).IsUnique();
            e.HasData(ContractTransitionSeed.All);
        });

        // أنواع العقود لكل منشأة: الرمز فريد ويُحفظ في CommercialContract.ContractType
        modelBuilder.Entity<ContractTypeDefinition>(e =>
        {
            e.Property(t => t.Code).HasMaxLength(64).IsRequired();
            e.Property(t => t.NameAr).HasMaxLength(200).IsRequired();
            e.Property(t => t.NameEn).HasMaxLength(200).IsRequired();
            e.Property(t => t.Workflow).HasMaxLength(16).IsRequired();
            e.Property(t => t.Billing).HasMaxLength(16).IsRequired();
            e.HasIndex(t => new { t.TenantId, t.Code }).IsUnique();
        });
        modelBuilder.Entity<ContractApproval>(e =>
        {
            e.HasIndex(a => new { a.TenantId, a.ContractId, a.Round });
            e.Property(a => a.Source).HasMaxLength(32);
            e.Property(a => a.SourceReference).HasMaxLength(64);
            e.Property(a => a.InvalidationReason).HasMaxLength(32);
        });
        modelBuilder.Entity<ContractStatusLog>().HasIndex(l => new { l.TenantId, l.ContractId });
        modelBuilder.Entity<ContractInvoice>().HasIndex(i => new { i.TenantId, i.ContractId });
        // المستخلص يُفوتر مرة واحدة، والدفعة المقدمة فاتورة واحدة لكل عقد
        modelBuilder.Entity<ContractInvoice>().HasIndex(i => new { i.TenantId, i.CertificateId }).IsUnique()
            .HasFilter("[CertificateId] IS NOT NULL AND [Kind] <> N'credit_note'");
        modelBuilder.Entity<ContractInvoice>().HasIndex(i => new { i.TenantId, i.ContractId, i.Kind }).IsUnique()
            .HasFilter("[Kind] = N'advance'").HasDatabaseName("IX_ContractInvoice_TenantId_ContractId_Advance");
        // فاتورة المستخلص تُلغى مرة واحدة: إشعار إلغاء واحد لكل مستخلص (يمنع العكس المزدوج عند التزامن)
        modelBuilder.Entity<ContractInvoice>().HasIndex(i => new { i.TenantId, i.CertificateId, i.Kind }).IsUnique()
            .HasFilter("[CertificateId] IS NOT NULL AND [Kind] = N'credit_note'").HasDatabaseName("IX_ContractInvoice_TenantId_CertificateId_CreditNote");
        modelBuilder.Entity<ContractCertificate>(e =>
        {
            e.Property(c => c.CertificateNumber).HasMaxLength(50).IsRequired();
            e.Property(c => c.Kind).HasMaxLength(16).IsRequired();
            e.Property(c => c.Status).HasMaxLength(16).IsRequired();
            e.Property(c => c.InvoiceNumber).HasMaxLength(50);
            e.HasIndex(c => new { c.TenantId, c.CertificateNumber }).IsUnique();
            e.HasIndex(c => new { c.TenantId, c.ContractId, c.SequenceNo }).IsUnique();
            // مستخلص مفتوح (مسودة/مقدَّم) واحد لكل عقد
            e.HasIndex(c => new { c.TenantId, c.ContractId }).IsUnique()
                .HasFilter("[Status] IN (N'draft', N'submitted')")
                .HasDatabaseName("IX_ContractCertificate_TenantId_ContractId_Open");
        });
        modelBuilder.Entity<CommercialContract>(e =>
        {
            e.Property(c => c.TenderStatus).HasMaxLength(16);
            e.Property(c => c.TenderNumber).HasMaxLength(100);
            e.Property(c => c.TenderRequirements).HasMaxLength(4000);
            e.Property(c => c.TenderResultNote).HasMaxLength(1000);
            e.HasIndex(c => new { c.TenantId, c.TenderStatus });
        });
        // مستند مواد المشروع بنوعه (تسليم/إرجاع/هدر)، والسحب من سطر تسليم (مرجع بلا قيد، مفهرس لحساب المتاح)
        modelBuilder.Entity<ProjectMaterialIssue>().Property(i => i.Kind).HasMaxLength(16).IsRequired();
        modelBuilder.Entity<ProjectMaterialIssueLine>().HasIndex(l => new { l.TenantId, l.SourceLineId });
        modelBuilder.Entity<ContractTenderRevision>(e =>
        {
            e.Property(r => r.SubmittedBy).HasMaxLength(200);
            e.Property(r => r.Note).HasMaxLength(1000);
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.RevisionNo }).IsUnique();
        });
        modelBuilder.Entity<ContractVariation>(e =>
        {
            e.Property(v => v.VariationNumber).HasMaxLength(50).IsRequired();
            e.Property(v => v.Title).HasMaxLength(300).IsRequired();
            e.Property(v => v.Reason).HasMaxLength(2000);
            e.Property(v => v.ClientReference).HasMaxLength(100);
            e.Property(v => v.Status).HasMaxLength(16).IsRequired();
            e.Property(v => v.ReturnNote).HasMaxLength(1000);
            e.Property(v => v.Notes).HasMaxLength(2000);
            e.HasIndex(v => new { v.TenantId, v.VariationNumber }).IsUnique();
            e.HasIndex(v => new { v.TenantId, v.ContractId, v.SequenceNo }).IsUnique();
        });
        modelBuilder.Entity<ContractVariationLine>(e =>
        {
            e.Property(l => l.Description).HasMaxLength(1000).IsRequired();
            e.Property(l => l.Unit).HasMaxLength(50).IsRequired();
            e.Property(l => l.LineCode).HasMaxLength(32);
            e.Property(l => l.SectionName).HasMaxLength(200);
            e.Property(l => l.LineKind).HasMaxLength(16).IsRequired();
            e.Property(l => l.Notes).HasMaxLength(500);
            e.HasOne(l => l.Variation).WithMany(v => v.Lines).HasForeignKey(l => l.VariationId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<CommercialContractItem>().HasIndex(i => new { i.TenantId, i.VariationId });
        modelBuilder.Entity<CommercialContractItem>().HasIndex(i => new { i.TenantId, i.MainContractItemId });
        modelBuilder.Entity<ContractCertificateDeduction>().Property(d => d.Description).HasMaxLength(300).IsRequired();
        modelBuilder.Entity<ContractCertificate>().Property(c => c.CreditNoteNumber).HasMaxLength(50);
        modelBuilder.Entity<ContractCertificateMaterial>(e =>
        {
            e.Property(m => m.IssueNumber).HasMaxLength(50).IsRequired();
            e.Property(m => m.Sku).HasMaxLength(100);
            e.Property(m => m.ItemName).HasMaxLength(300);
            e.Property(m => m.Unit).HasMaxLength(20);
            e.HasOne(m => m.Certificate).WithMany(c => c.Materials).HasForeignKey(m => m.CertificateId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(m => new { m.CertificateId, m.IssueLineId }).IsUnique();
            e.HasIndex(m => new { m.TenantId, m.IssueLineId });
        });
        // أدلة المستخلص من التقارير اليومية: سطر الإنجاز مرة واحدة في المستخلص، والفهرس لحساب المخصص منه في المستخلصات الأخرى
        modelBuilder.Entity<ContractCertificateEvidence>(e =>
        {
            e.HasOne(x => x.Certificate).WithMany(c => c.Evidence).HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.CertificateId, x.HourEntryId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.HourEntryId });
            e.HasIndex(x => new { x.TenantId, x.ReportId });
        });
        modelBuilder.Entity<ContractCertificate>(e =>
        {
            e.Property(c => c.RejectedBy).HasMaxLength(200);
            e.Property(c => c.CancelledBy).HasMaxLength(200);
        });
        modelBuilder.Entity<ContractCertificateLine>(e =>
        {
            e.Property(l => l.LineCode).HasMaxLength(32);
            e.Property(l => l.SectionName).HasMaxLength(200);
            e.Property(l => l.LineKind).HasMaxLength(16).IsRequired();
            e.HasIndex(l => new { l.CertificateId, l.ContractItemId }).IsUnique();
        });
        modelBuilder.Entity<CommercialContractItem>(e =>
        {
            e.Property(i => i.LineCode).HasMaxLength(32);
            e.Property(i => i.SectionName).HasMaxLength(200);
            e.Property(i => i.LineKind).HasMaxLength(16).IsRequired().HasDefaultValue(ContractBoqLineKinds.Measured);
            e.Property(i => i.UnitDescription).HasMaxLength(200);
            e.Property(i => i.DescriptionEn).HasMaxLength(2000);
            e.Property(i => i.SectionNameEn).HasMaxLength(200);
            // مصدر السطر في المكتبة بلا قيد (نسخة مستقلة)، ومفهرس لتقارير «أين استُخدم البند»
            e.HasIndex(i => new { i.TenantId, i.WorkItemId });
        });
        // احتياجات مواد المشروع: خطة واحدة لكل عقد، وأسطرها تُحذف معها. مرجع البند/البند الفرعي بلا قيد (أسطر العقد تُستبدل في مسودته).
        modelBuilder.Entity<ProjectMaterialPlan>(e =>
        {
            e.Property(p => p.Status).HasMaxLength(16).IsRequired();
            e.Property(p => p.Notes).HasMaxLength(1000);
            e.Property(p => p.ReturnNote).HasMaxLength(500);
            e.Property(p => p.SubmittedBy).HasMaxLength(200);
            e.Property(p => p.ApprovedBy).HasMaxLength(200);
            e.HasIndex(p => new { p.TenantId, p.ContractId }).IsUnique();
        });
        modelBuilder.Entity<ProjectMaterialRequirement>(e =>
        {
            e.Property(r => r.Unit).HasMaxLength(20).IsRequired();
            e.Property(r => r.Source).HasMaxLength(16).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(500);
            e.Property(r => r.BaselineQuantity).HasPrecision(18, 4);
            e.Property(r => r.StudyQuantity).HasPrecision(18, 4);
            e.Property(r => r.RowVersion).IsRowVersion();
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.ProductId });
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.ResourceId });
        });
        // تعديلات الاحتياجات من أوامر التغيير: تعديل واحد لكل أمر، وأسطره تُحذف معه
        modelBuilder.Entity<ProjectMaterialAdjustment>(e =>
        {
            e.Property(a => a.Status).HasMaxLength(16).IsRequired();
            e.Property(a => a.VariationNumber).HasMaxLength(50);
            e.Property(a => a.Notes).HasMaxLength(1000);
            e.Property(a => a.DecidedBy).HasMaxLength(200);
            e.Property(a => a.DecisionNote).HasMaxLength(500);
            e.HasIndex(a => new { a.TenantId, a.ContractId, a.Status });
            e.HasIndex(a => new { a.TenantId, a.VariationId }).IsUnique().HasFilter("[VariationId] IS NOT NULL");
            e.HasMany(a => a.Lines).WithOne(l => l.Adjustment).HasForeignKey(l => l.AdjustmentId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ProjectMaterialAdjustmentLine>(e =>
        {
            e.Property(l => l.Unit).HasMaxLength(20).IsRequired();
            e.Property(l => l.Notes).HasMaxLength(500);
            e.Property(l => l.ItemQuantityChange).HasPrecision(18, 4);
            e.Property(l => l.QuantityPerUnit).HasPrecision(18, 6);
            e.Property(l => l.ProposedQuantityChange).HasPrecision(18, 4);
            e.Property(l => l.QuantityChange).HasPrecision(18, 4);
            e.HasIndex(l => new { l.TenantId, l.RequirementId });
        });
        // إعداد مشروع المقاولات: ملف واحد لكل عقد. القيد على العقد «منع الحذف» (كبقية تابعيه)، وحذف المسودة يحذفها صراحة. مرجع بند المرحلة لسطر العقد بلا قيد.
        modelBuilder.Entity<ConstructionProjectProfile>(e =>
        {
            e.Property(p => p.Notes).HasMaxLength(1000);
            e.HasIndex(p => new { p.TenantId, p.ContractId }).IsUnique();
            e.HasOne<CommercialContract>().WithMany().HasForeignKey(p => p.ContractId);
            e.Property(p => p.SiteLatitude).HasPrecision(9, 6);
            e.Property(p => p.SiteLongitude).HasPrecision(9, 6);
            e.Property(p => p.GeofenceRadiusMeters).HasDefaultValue(ProjectGeofence.DefaultRadiusMeters);
            e.Property(p => p.MaxGpsAccuracyMeters).HasDefaultValue(ProjectGeofence.DefaultMaxAccuracyMeters);
            e.Property(p => p.OutOfRangePolicy).HasMaxLength(16).IsRequired().HasDefaultValue(OutOfRangePolicies.Reject);
        });
        // الحضور اليومي: سجل واحد للموظف في اليوم (الفهرس الفريد يردّ التسجيل المتزامن)، ودليل الموقع حضور واحد وانصراف واحد للسجل.
        // المشروع على السجل ودليله «منع الحذف» كبقية تابعي العقد؛ الحضور الميداني لا يُسجَّل إلا على مشروع في التنفيذ.
        modelBuilder.Entity<AttendanceRecord>(e =>
        {
            e.Property(r => r.Source).HasMaxLength(16).IsRequired().HasDefaultValue(AttendanceSources.Manual);
            e.Property(r => r.GpsStatus).HasMaxLength(24);
            e.HasIndex(r => new { r.TenantId, r.EmployeeId, r.Date }).IsUnique();
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.Date });
            e.HasOne<CommercialContract>().WithMany().HasForeignKey(r => r.ContractId);
            e.HasMany(r => r.Punches).WithOne(p => p.Record).HasForeignKey(p => p.AttendanceRecordId);
        });
        modelBuilder.Entity<AttendanceGpsPunch>(e =>
        {
            e.Property(p => p.Kind).HasMaxLength(16).IsRequired();
            e.Property(p => p.Latitude).HasPrecision(9, 6);
            e.Property(p => p.Longitude).HasPrecision(9, 6);
            e.Property(p => p.AccuracyMeters).HasPrecision(9, 1);
            e.Property(p => p.DistanceMeters).HasPrecision(12, 1);
            e.HasIndex(p => new { p.AttendanceRecordId, p.Kind }).IsUnique();
            e.HasOne<CommercialContract>().WithMany().HasForeignKey(p => p.ContractId);
            e.Property(p => p.ExceptionReason).HasMaxLength(500);
            e.Property(p => p.ReviewStatus).HasMaxLength(16);
            e.Property(p => p.ReviewNote).HasMaxLength(500);
            e.Property(p => p.ReviewedBy).HasMaxLength(200);
            // قائمة الاستثناءات المعلّقة للمشروع
            e.HasIndex(p => new { p.TenantId, p.ContractId, p.ReviewStatus });
        });
        modelBuilder.Entity<Tenant>().Property(t => t.TimeZoneId).HasMaxLength(64).IsRequired().HasDefaultValue(TenantTimeZone.Default);
        modelBuilder.Entity<ProjectPhase>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(200).IsRequired();
            e.Property(p => p.Notes).HasMaxLength(500);
            e.Property(p => p.Description).HasMaxLength(1000);
            e.Property(p => p.PredecessorIds).HasMaxLength(2000);
            e.Property(p => p.Source).HasMaxLength(16).IsRequired().HasDefaultValue(PlanItemSources.Manual);
            e.Property(p => p.WeightPercent).HasPrecision(9, 4);
            e.HasIndex(p => new { p.TenantId, p.ContractId });
            e.HasOne<CommercialContract>().WithMany().HasForeignKey(p => p.ContractId);
            e.HasMany(p => p.Items).WithOne(i => i.Phase).HasForeignKey(i => i.PhaseId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ProjectPhaseItem>(e => e.HasIndex(i => new { i.TenantId, i.PhaseId, i.ContractItemId }).IsUnique());
        modelBuilder.Entity<ProjectMember>(e =>
        {
            e.Property(m => m.Role).HasMaxLength(32).IsRequired();
            e.Property(m => m.Notes).HasMaxLength(300);
            e.HasIndex(m => new { m.TenantId, m.ContractId, m.UserId }).IsUnique().HasFilter("[UserId] IS NOT NULL");
            e.HasIndex(m => new { m.TenantId, m.ContractId, m.EmployeeId }).IsUnique().HasFilter("[EmployeeId] IS NOT NULL");
            // استعلام نطاق «المسندة إليه» يبحث بالمستخدم
            e.HasIndex(m => new { m.TenantId, m.UserId });
            // الموظف بقيد (منشأة واحدة): لا يُحذف ملف موظف عضو في مشروع
            e.HasOne<Employee>().WithMany().HasForeignKey(m => m.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            // المستخدم بلا قيد (دليل المستخدمين يُنسخ بين قواعد المنشآت)؛ الخدمة تتحقق أنه فعّال عند الإسناد
            e.HasOne<CommercialContract>().WithMany().HasForeignKey(m => m.ContractId);
        });
        modelBuilder.Entity<ProjectMemberRoleDefinition>(e =>
        {
            e.Property(r => r.Code).HasMaxLength(32).IsRequired();
            e.Property(r => r.NameAr).HasMaxLength(100).IsRequired();
            e.Property(r => r.NameEn).HasMaxLength(100);
            e.HasIndex(r => new { r.TenantId, r.Code }).IsUnique();
            e.HasIndex(r => new { r.TenantId, r.NameAr }).IsUnique();
        });
        // موارد المشروع بتكلفة ساعتها، وخطة الإنجاز اليومية، والتقرير اليومي بأسطره (تُحذف معه). مراجع بنود العقد بلا قيد.
        modelBuilder.Entity<ProjectResource>(e =>
        {
            e.Property(r => r.Kind).HasMaxLength(32).IsRequired();
            e.Property(r => r.EquipmentCostMethod).HasMaxLength(20);
            e.Property(r => r.Name).HasMaxLength(200).IsRequired();
            e.Property(r => r.Code).HasMaxLength(50);
            e.Property(r => r.Category).HasMaxLength(100);
            e.Property(r => r.RateBasis).HasMaxLength(16).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(500);
            e.HasIndex(r => new { r.TenantId, r.ContractId });
            e.HasIndex(r => new { r.TenantId, r.EmployeeId });
        });
        modelBuilder.Entity<ProjectDailyPlan>(e =>
        {
            e.Property(p => p.Notes).HasMaxLength(300);
            e.Property(p => p.RowVersion).IsRowVersion();
            e.HasIndex(p => new { p.TenantId, p.ContractId, p.ContractItemId, p.EffectiveFrom }).IsUnique();
        });
        modelBuilder.Entity<SiteDailyReport>(e =>
        {
            e.Property(r => r.Status).HasMaxLength(16).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(1000);
            e.Property(r => r.ReturnNote).HasMaxLength(500);
            e.Property(r => r.PreparedBy).HasMaxLength(200);
            e.Property(r => r.SubmittedBy).HasMaxLength(200);
            e.Property(r => r.ApprovedBy).HasMaxLength(200);
            e.Property(r => r.RowVersion).IsRowVersion();
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.ReportDate }).IsUnique();
            e.HasMany(r => r.Hours).WithOne(h => h.Report).HasForeignKey(h => h.ReportId);
            e.HasMany(r => r.Resources).WithOne(u => u.Report).HasForeignKey(u => u.ReportId);
            e.HasMany(r => r.Materials).WithOne(m => m.Report).HasForeignKey(m => m.ReportId);
        });
        modelBuilder.Entity<SiteHourEntry>(e =>
        {
            e.Property(h => h.DowntimeReason).HasMaxLength(32);
            e.Property(h => h.Notes).HasMaxLength(300);
            e.HasIndex(h => new { h.TenantId, h.ContractItemId });
        });
        modelBuilder.Entity<SiteResourceUsage>(e =>
        {
            e.Property(u => u.IdleReason).HasMaxLength(32);
            e.Property(u => u.Notes).HasMaxLength(300);
        });
        modelBuilder.Entity<SiteRentalAccrual>(e =>
        {
            e.HasIndex(a => new { a.TenantId, a.ReportId, a.ProjectResourceId }).IsUnique();
            e.HasIndex(a => new { a.TenantId, a.SupplierId, a.CostCenterId });
            e.Ignore(a => a.OpenAmount);
        });
        modelBuilder.Entity<SiteRentalAccrualMovement>(e =>
        {
            e.Property(m => m.Kind).HasMaxLength(16).IsRequired();
            e.Property(m => m.AccountCode).HasMaxLength(32);
            e.Property(m => m.Note).HasMaxLength(500);
            e.Property(m => m.CreatedBy).HasMaxLength(200);
            e.HasIndex(m => new { m.TenantId, m.SupplierId, m.CostCenterId });
            // استحقاق التقرير وفرق كل إعادة اعتماد مرة واحدة لكل آلية (ضمان على مستوى قاعدة البيانات ضد تكرار التعديل)
            e.HasIndex(m => new { m.AccrualId, m.Revision }).IsUnique()
                .HasFilter($"[Kind] IN (N'{SiteRentalMovementKinds.Accrual}', N'{SiteRentalMovementKinds.Adjustment}')");
        });
        modelBuilder.Entity<SiteMaterialUsage>(e =>
        {
            e.Property(m => m.Unit).HasMaxLength(20).IsRequired();
            e.Property(m => m.Notes).HasMaxLength(300);
        });
        // المعدات والآليات: السجل والإسناد وسجل التشغيل وأوامر الصيانة بقطعها (تُحذف معها) وعقود الإيجار
        modelBuilder.Entity<Equipment>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.Category).HasMaxLength(100);
            e.Property(x => x.Brand).HasMaxLength(100);
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.SerialNumber).HasMaxLength(100);
            e.Property(x => x.PlateNumber).HasMaxLength(50);
            e.Property(x => x.Capacity).HasMaxLength(100);
            e.Property(x => x.Specifications).HasMaxLength(1000);
            e.Property(x => x.Ownership).HasMaxLength(16).IsRequired();
            e.Property(x => x.CostMethod).HasMaxLength(20).IsRequired().HasDefaultValue(EquipmentCostMethods.InternalRate);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.RateBasis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            // أصل ثابت واحد لمعدة واحدة
            e.HasIndex(x => new { x.TenantId, x.FixedAssetId }).IsUnique().HasFilter("[FixedAssetId] IS NOT NULL");
        });
        modelBuilder.Entity<EquipmentAssignment>(e =>
        {
            e.Property(x => x.SiteName).HasMaxLength(200);
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.ReturnNotes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.ContractId });
            // إسناد نشط واحد للمعدة (ضمان على مستوى قاعدة البيانات)
            e.HasIndex(x => new { x.TenantId, x.EquipmentId }).IsUnique().HasFilter("[Status] = N'active'");
        });
        modelBuilder.Entity<EquipmentLog>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.ExpenseAccountCode).HasMaxLength(32);
            e.Property(x => x.CreditAccountCode).HasMaxLength(32);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.Date });
        });
        modelBuilder.Entity<EquipmentMaintenanceOrder>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Type).HasMaxLength(16).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            e.Property(x => x.WorkDone).HasMaxLength(2000);
            e.Property(x => x.ExpenseAccountCode).HasMaxLength(32);
            e.Property(x => x.CreditAccountCode).HasMaxLength(32);
            e.Property(x => x.StatusBefore).HasMaxLength(20);
            e.Property(x => x.CompletedBy).HasMaxLength(200);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.Status });
            e.HasMany(x => x.Parts).WithOne(p => p.Order).HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<EquipmentMaintenancePart>(e =>
        {
            e.Property(x => x.ItemName).HasMaxLength(300).IsRequired();
            e.Property(x => x.Sku).HasMaxLength(100);
            e.Property(x => x.Unit).HasMaxLength(50);
        });
        // حصص الإهلاك الفعلي الموزّعة على المشاريع: سطر لكل أصل وفترة ومشروع
        modelBuilder.Entity<EquipmentDepreciationAllocation>(e =>
        {
            e.Property(x => x.Period).HasMaxLength(7).IsRequired();
            e.Property(x => x.Hours).HasPrecision(18, 4);
            e.Property(x => x.BasisHours).HasPrecision(18, 4);
            e.HasIndex(x => new { x.TenantId, x.FixedAssetId, x.Period, x.ContractId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.Period });
        });
        // تسعيرات إيراد المعدات: الافتراضية والخاصة بعقد، بفترة سريان
        modelBuilder.Entity<EquipmentRevenueRate>(e =>
        {
            e.Property(x => x.Basis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.ContractId, x.EffectiveFrom });
            e.HasIndex(x => new { x.TenantId, x.ContractItemId });
        });
        modelBuilder.Entity<EquipmentRentalContract>(e =>
        {
            e.Property(x => x.ContractNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.RateBasis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Terms).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.Status });
        });
        modelBuilder.Entity<ConstructionResource>(e =>
        {
            e.Property(r => r.Code).HasMaxLength(32).IsRequired();
            e.Property(r => r.NameAr).HasMaxLength(200).IsRequired();
            e.Property(r => r.NameEn).HasMaxLength(200);
            e.Property(r => r.ResourceType).HasMaxLength(16).IsRequired();
            e.Property(r => r.Unit).HasMaxLength(20).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(500);
            e.Property(r => r.CostSource).HasMaxLength(16).IsRequired().HasDefaultValue(ResourceCostSources.Manual);
            e.Property(r => r.HrJobTitle).HasMaxLength(200);
            e.Property(r => r.HoursPerUnit).HasDefaultValue(1m);
            e.Property(r => r.Category).HasMaxLength(100);
            e.Property(r => r.EquipmentOwnership).HasMaxLength(16);
        });
        // خطة التنفيذ (واحدة لكل عقد) واحتياجات العمالة والمعدات والنسخ المرجعية المجمّدة: مراجع العقد والمراحل والأسطر بلا قيد
        modelBuilder.Entity<ProjectExecutionPlan>(e =>
        {
            e.Property(p => p.Status).HasMaxLength(16).IsRequired();
            e.Property(p => p.GeneratedBy).HasMaxLength(200);
            e.Property(p => p.SubmittedBy).HasMaxLength(200);
            e.Property(p => p.ApprovedBy).HasMaxLength(200);
            e.Property(p => p.Notes).HasMaxLength(1000);
            e.Property(p => p.ReturnNote).HasMaxLength(500);
            e.Property(p => p.StudyFingerprint).HasMaxLength(64);
            e.HasIndex(p => new { p.TenantId, p.ContractId }).IsUnique();
        });
        modelBuilder.Entity<ProjectResourceRequirement>(e =>
        {
            e.Property(r => r.ResourceType).HasMaxLength(16).IsRequired();
            e.Property(r => r.Name).HasMaxLength(200).IsRequired();
            e.Property(r => r.Category).HasMaxLength(100);
            e.Property(r => r.Unit).HasMaxLength(20).IsRequired();
            e.Property(r => r.Ownership).HasMaxLength(16);
            e.Property(r => r.Source).HasMaxLength(16).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(500);
            e.Property(r => r.Quantity).HasPrecision(18, 6);
            e.Property(r => r.StudyQuantity).HasPrecision(18, 6);
            e.HasIndex(r => new { r.TenantId, r.ContractId });
        });
        // سجل تغييرات خطة التنفيذ (للعرض بترتيب الزمن لكل مشروع)
        modelBuilder.Entity<ProjectPlanChange>(e =>
        {
            e.Property(c => c.ItemKind).HasMaxLength(16).IsRequired();
            e.Property(c => c.ItemName).HasMaxLength(200).IsRequired();
            e.Property(c => c.Action).HasMaxLength(16).IsRequired();
            e.Property(c => c.Field).HasMaxLength(32);
            e.Property(c => c.StudyValue).HasMaxLength(200);
            e.Property(c => c.OldValue).HasMaxLength(200);
            e.Property(c => c.NewValue).HasMaxLength(200);
            e.Property(c => c.Reason).HasMaxLength(500);
            e.Property(c => c.ChangedBy).HasMaxLength(200);
            e.HasIndex(c => new { c.TenantId, c.ContractId, c.ChangedAt });
        });
        modelBuilder.Entity<ProjectSnapshot>(e =>
        {
            e.Property(s => s.Kind).HasMaxLength(32).IsRequired();
            e.Property(s => s.Json).IsRequired();
            e.Property(s => s.TakenBy).HasMaxLength(200);
            e.HasIndex(s => new { s.TenantId, s.ContractId, s.Kind, s.Revision });
        });
        // تحليل تكلفة سطر جدول الكميات المجمّد (دراسة الجدوى): مراجع السطر والمورد وسطر السجل بلا قيد
        modelBuilder.Entity<ContractItemResourceCost>(e =>
        {
            e.Property(r => r.ResourceType).HasMaxLength(16).IsRequired();
            e.Property(r => r.ResourceCode).HasMaxLength(32).IsRequired();
            e.Property(r => r.ResourceName).HasMaxLength(200).IsRequired();
            e.Property(r => r.Unit).HasMaxLength(20).IsRequired();
            e.Property(r => r.CostSource).HasMaxLength(16).IsRequired();
            e.Property(r => r.CostStatus).HasMaxLength(16).IsRequired();
            e.Property(r => r.OverrideReason).HasMaxLength(300);
            e.Property(r => r.PricedBy).HasMaxLength(200);
            e.Property(r => r.Quantity).HasPrecision(18, 6);
            e.Property(r => r.QuantityPerUnit).HasPrecision(18, 6);
            e.HasIndex(r => new { r.TenantId, r.ContractId, r.ContractItemId });
        });
        // سجل تكلفة المورد: يُضاف إليه فقط، والتكلفة السارية = أحدث سطر تاريخه ≤ اليوم
        modelBuilder.Entity<ConstructionResourceCost>(e =>
        {
            e.Property(c => c.Currency).HasMaxLength(8).IsRequired();
            e.Property(c => c.Source).HasMaxLength(16).IsRequired();
            e.Property(c => c.Unit).HasMaxLength(20).IsRequired();
            e.Property(c => c.RateBasis).HasMaxLength(16);
            e.Property(c => c.Reason).HasMaxLength(300);
            e.Property(c => c.CreatedBy).HasMaxLength(200);
            e.HasIndex(c => new { c.TenantId, c.ResourceId, c.EffectiveFrom });
        });
        modelBuilder.Entity<WorkItem>(e =>
        {
            e.Property(w => w.Code).HasMaxLength(32).IsRequired();
            e.Property(w => w.NameAr).HasMaxLength(500).IsRequired();
            e.Property(w => w.NameEn).HasMaxLength(500);
            e.Property(w => w.SectionName).HasMaxLength(200);
            e.Property(w => w.SectionNameEn).HasMaxLength(200);
            e.Property(w => w.Unit).HasMaxLength(20).IsRequired();
            e.Property(w => w.UnitDescription).HasMaxLength(200);
            e.Property(w => w.LineKind).HasMaxLength(16).IsRequired();
            e.Property(w => w.PricingMode).HasMaxLength(16).IsRequired();
            e.Property(w => w.Notes).HasMaxLength(1000);
        });
        modelBuilder.Entity<WorkItemSubItem>(e =>
        {
            e.Property(s => s.LineCode).HasMaxLength(32);
            e.Property(s => s.Description).HasMaxLength(500).IsRequired();
            e.Property(s => s.Unit).HasMaxLength(20).IsRequired();
            e.Property(s => s.QuantityMode).HasMaxLength(16).IsRequired();
            e.Property(s => s.QuantityFactor).HasPrecision(18, 6);
        });
        // احتياج البند: يُحذف مع البند، ومرجعه لبنده الفرعي بلا قيد (مسار حذف واحد)، ومورده لا يُحذف وهو مستخدم
        modelBuilder.Entity<WorkItemComponent>(e =>
        {
            e.Property(c => c.QuantityMode).HasMaxLength(16).IsRequired();
            e.Property(c => c.ConsumptionFactor).HasPrecision(18, 6);
            e.HasIndex(c => c.SubItemId);
        });
        modelBuilder.Entity<ConstructionResourceComponent>(e =>
        {
            e.Property(c => c.Quantity).HasPrecision(18, 6);
            e.HasIndex(c => new { c.ResourceId, c.ComponentResourceId }).IsUnique();
        });
        modelBuilder.Entity<CommercialContract>(e =>
        {
            e.Property(c => c.FeasibilityStatus).HasMaxLength(16);
            e.Property(c => c.FeasibilityNumber).HasMaxLength(32);
            e.HasIndex(c => new { c.TenantId, c.FeasibilityStatus });
            e.Property(c => c.ProjectName).HasMaxLength(200);
            e.Property(c => c.ProjectNameEn).HasMaxLength(200);
            e.Property(c => c.ProjectLocation).HasMaxLength(200);
            e.Property(c => c.ConsultantName).HasMaxLength(200);
        });
        // بيان الاستلام لا يُفوتر مرتين (فوترة بعد الاستلام)
        modelBuilder.Entity<ContractInvoice>().HasIndex(i => new { i.TenantId, i.DeliveryNoteId, i.Kind }).IsUnique()
            .HasFilter("[DeliveryNoteId] IS NOT NULL AND [Kind] <> N'credit_note'");
        modelBuilder.Entity<ContractAttachment>().HasIndex(a => new { a.TenantId, a.ContractId });
        modelBuilder.Entity<ContractCertificateItemAttachment>(e =>
        {
            e.Property(a => a.Category).HasMaxLength(32).IsRequired();
            e.Property(a => a.Note).HasMaxLength(300);
            e.Property(a => a.FileName).HasMaxLength(200).IsRequired();
            e.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
            e.Property(a => a.UploadedBy).HasMaxLength(200);
            e.HasIndex(a => new { a.TenantId, a.CertificateId, a.ContractItemId });
            e.HasIndex(a => new { a.TenantId, a.ProjectContractId });
        });
        modelBuilder.Entity<SiteReportItemAttachment>(e =>
        {
            e.Property(a => a.Category).HasMaxLength(32).IsRequired();
            e.Property(a => a.Note).HasMaxLength(300);
            e.Property(a => a.FileName).HasMaxLength(200).IsRequired();
            e.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
            e.Property(a => a.UploadedBy).HasMaxLength(200);
            e.HasIndex(a => new { a.TenantId, a.ReportId, a.ContractItemId });
            e.HasIndex(a => new { a.TenantId, a.ContractId });
        });

        // المرفقات المشتركة للوحدات الجديدة (الورش والتأجير): السجل بلا محتوى، والمحتوى عند مزوده
        modelBuilder.Entity<DocumentAttachment>(e =>
        {
            e.Property(a => a.OwnerType).HasMaxLength(64).IsRequired();
            e.Property(a => a.Category).HasMaxLength(32).IsRequired();
            e.Property(a => a.Note).HasMaxLength(300);
            e.Property(a => a.FileName).HasMaxLength(200).IsRequired();
            e.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
            e.Property(a => a.Checksum).HasMaxLength(64).IsRequired();
            e.Property(a => a.StorageProvider).HasMaxLength(32).IsRequired();
            e.Property(a => a.StorageKey).HasMaxLength(400).IsRequired();
            e.Property(a => a.UploadedBy).HasMaxLength(200);
            e.Property(a => a.DeletedBy).HasMaxLength(200);
            e.HasIndex(a => new { a.TenantId, a.OwnerType, a.OwnerId });
        });
        modelBuilder.Entity<DocumentAttachmentContent>(e =>
        {
            e.HasIndex(c => new { c.TenantId, c.AttachmentId }).IsUnique();
        });

        // وحدة المشاريع المحاسبية المستقلة: لا تعتمد على CommercialContract أو جداول المقاولات.
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.Project>(e =>
        {
            e.Property(x => x.ProjectNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CustomerVatNumber).HasMaxLength(50);
            e.Property(x => x.ContractNumber).HasMaxLength(100);
            e.Property(x => x.PurchaseOrderNumber).HasMaxLength(100);
            e.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.Property(x => x.ContractValueMode).HasMaxLength(16).IsRequired().HasDefaultValue(ERP.Core.Models.Accounting.Projects.ProjectContractValueModes.Items);
            e.Property(x => x.ContractValueOverrideReason).HasMaxLength(500);
            e.Property(x => x.CustomerVendorNumber).HasMaxLength(100);
            e.Property(x => x.BillingZone).HasMaxLength(50);
            e.Property(x => x.SignatoryName).HasMaxLength(200);
            e.Property(x => x.SignatoryTitle).HasMaxLength(100);
            e.Property(x => x.PreparerName).HasMaxLength(200);
            e.Property(x => x.PreparerTitle).HasMaxLength(100);
            e.Property(x => x.ClientApprovalRoles).HasMaxLength(500);
            e.Property(x => x.ContractValue).HasPrecision(19, 4);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.ProjectNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.CustomerId, x.Status });
            e.HasOne<ERP.Core.Models.Shared.Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.Agreement>().WithMany().HasForeignKey(x => x.AgreementId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.CostCenter>().WithMany().HasForeignKey(x => x.CostCenterId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectItem>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50);
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(50).IsRequired();
            e.Property(x => x.MeasurementMethod).HasMaxLength(16).IsRequired();
            e.Property(x => x.VatCategory).HasMaxLength(24).IsRequired();
            e.Property(x => x.VatExemptionReasonCode).HasMaxLength(32);
            e.Property(x => x.ContractQuantity).HasPrecision(19, 4);
            e.Property(x => x.UnitPrice).HasPrecision(19, 4);
            e.Property(x => x.ContractAmount).HasPrecision(19, 4);
            e.Property(x => x.VatRate).HasPrecision(9, 4);
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.LineNumber }).IsUnique();
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ERP.Core.Models.Accounting.Account>().WithMany().HasForeignKey(x => x.RevenueAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings>(e =>
        {
            e.Property(x => x.VatTreatment).HasMaxLength(24);
            e.Property(x => x.AdvanceRecoveryMethod).HasMaxLength(32);
            e.Property(x => x.DefaultVatRate).HasPrecision(9, 4);
            e.Property(x => x.AdvancePercent).HasPrecision(9, 4);
            e.Property(x => x.AdvanceFixedAmount).HasPrecision(19, 4);
            e.Property(x => x.AdvanceRecoveryPercent).HasPrecision(9, 4);
            e.Property(x => x.AdvanceRecoveryCap).HasPrecision(19, 4);
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.VersionNumber }).IsUnique();
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            foreach (var property in new[] { nameof(ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings.CustomerAccountId), nameof(ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings.RevenueAccountId), nameof(ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings.AdvanceAccountId), nameof(ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings.AdvanceRecoveryAccountId) })
                e.HasOne<ERP.Core.Models.Accounting.Account>().WithMany().HasForeignKey(property).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectDeductionRule>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(32).IsRequired();
            e.Property(x => x.CalculationMode).HasMaxLength(16).IsRequired();
            e.Property(x => x.CalculationBasis).HasMaxLength(32).IsRequired();
            e.Property(x => x.SettlementMode).HasMaxLength(32).IsRequired();
            e.Property(x => x.TaxTreatment).HasMaxLength(24).IsRequired();
            e.Property(x => x.Rate).HasPrecision(9, 4);
            e.Property(x => x.FixedAmount).HasPrecision(19, 4);
            e.Property(x => x.MaximumAmount).HasPrecision(19, 4);
            e.Property(x => x.MaximumPercent).HasPrecision(9, 4);
            e.HasIndex(x => new { x.TenantId, x.SettingsId, x.Type }).IsUnique();
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProjectFinancialSettings>().WithMany(x => x.DeductionRules).HasForeignKey(x => x.SettingsId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ERP.Core.Models.Accounting.Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectAdvance>(e =>
        {
            e.Property(x => x.AdvanceNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.InvoiceNumber).HasMaxLength(50);
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.AmountBeforeVat).HasPrecision(19, 4);
            e.Property(x => x.VatAmount).HasPrecision(19, 4);
            e.Property(x => x.TotalAmount).HasPrecision(19, 4);
            e.Property(x => x.RecoveredAmount).HasPrecision(19, 4);
            e.Property(x => x.RefundedAmount).HasPrecision(19, 4);
            e.HasIndex(x => new { x.TenantId, x.AdvanceNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.Status });
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProgressCertificate>(e =>
        {
            e.Property(x => x.CertificateNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.InvoiceNumber).HasMaxLength(50);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.Property(x => x.ReturnNote).HasMaxLength(1000);
            foreach (var property in new[] { nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.PreviousWorkValue), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.CurrentWorkValue), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.CumulativeWorkValue), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.TaxableAmount), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.VatAmount), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.TotalWithVat), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.TotalDeductions), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificate.NetPayable) }) e.Property<decimal>(property).HasPrecision(19, 4);
            e.Property(x => x.VatRate).HasPrecision(9, 4);
            e.Property(x => x.Version).IsConcurrencyToken();
            e.HasIndex(x => new { x.TenantId, x.CertificateNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.SequenceNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ProjectId }).IsUnique().HasFilter("[Status] IN (N'draft', N'submitted', N'under_review', N'returned')").HasDatabaseName("IX_ProjectCertificate_TenantId_ProjectId_Open");
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Deductions).WithOne().HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProgressCertificateItem>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(50);
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(50).IsRequired();
            e.Property(x => x.MeasurementMethod).HasMaxLength(16).IsRequired();
            foreach (var property in new[] { nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.ContractQuantity), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.UnitPrice), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.PreviousQuantity), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.CurrentQuantity), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.CumulativeQuantity), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.PreviousAmount), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.CurrentAmount), nameof(ERP.Core.Models.Accounting.Projects.ProgressCertificateItem.CumulativeAmount) }) e.Property<decimal>(property).HasPrecision(19, 4);
            e.Property(x => x.CompletionPercent).HasPrecision(9, 4);
            e.Property(x => x.VatRate).HasPrecision(9, 4);
            e.Property(x => x.VatCategory).HasMaxLength(24).IsRequired();
            e.Property(x => x.VatAmount).HasPrecision(19, 4);
            e.HasIndex(x => new { x.TenantId, x.CertificateId, x.ProjectItemId }).IsUnique();
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProjectItem>().WithMany().HasForeignKey(x => x.ProjectItemId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProgressCertificateDeduction>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(32).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300).IsRequired();
            e.Property(x => x.CalculationBasis).HasMaxLength(32).IsRequired();
            e.Property(x => x.TaxTreatment).HasMaxLength(24).IsRequired();
            e.Property(x => x.ManualReason).HasMaxLength(500);
            e.Property(x => x.BasisAmount).HasPrecision(19, 4);
            e.Property(x => x.Rate).HasPrecision(9, 4);
            e.Property(x => x.Amount).HasPrecision(19, 4);
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProjectAdvance>().WithMany().HasForeignKey(x => x.AdvanceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.Account>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectCertificateTransition>(e =>
        {
            e.Property(x => x.FromStatus).HasMaxLength(20).IsRequired();
            e.Property(x => x.ToStatus).HasMaxLength(20).IsRequired();
            e.Property(x => x.UserName).HasMaxLength(200);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.TenantId, x.CertificateId, x.At });
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProgressCertificate>().WithMany().HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectInvoiceLink>(e =>
        {
            e.Property(x => x.Purpose).HasMaxLength(32).IsRequired();
            e.Property(x => x.InvoiceNumber).HasMaxLength(50).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.InvoiceId }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.CertificateId }).IsUnique().HasFilter("[CertificateId] IS NOT NULL");
            e.HasIndex(x => new { x.TenantId, x.AdvanceId }).IsUnique().HasFilter("[AdvanceId] IS NOT NULL");
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.Purpose });
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProgressCertificate>().WithMany().HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProjectAdvance>().WithMany().HasForeignKey(x => x.AdvanceId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ERP.Core.Models.Accounting.Projects.ProjectRetentionSettlement>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(19, 4);
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.ReferenceNumber).HasMaxLength(100);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.TenantId, x.ProjectId, x.SettlementDate });
            e.HasOne<ERP.Core.Models.Accounting.Projects.Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ERP.Core.Models.Accounting.Projects.ProgressCertificate>().WithMany().HasForeignKey(x => x.CertificateId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        });

        // تأجير المعدات للعملاء: الفئات والأسعار والحجوزات بأسطرها
        modelBuilder.Entity<RentalCategory>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<RentalRate>(e =>
        {
            e.Property(x => x.Basis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.CategoryId, x.Basis });
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.Basis });
        });
        modelBuilder.Entity<RentalBooking>(e =>
        {
            e.Property(x => x.BookingNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.BookingNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasMany(x => x.Lines).WithOne(l => l.Booking).HasForeignKey(l => l.BookingId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalBookingLine>(e =>
        {
            e.Property(x => x.Basis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            // فحص التوفر: أسطر المعدة المتداخلة مع فترة
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.From, x.To });
        });
        modelBuilder.Entity<RentalContract>(e =>
        {
            e.Property(x => x.ContractNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Term).HasMaxLength(16).IsRequired();
            e.Property(x => x.BillingCycle).HasMaxLength(16).IsRequired();
            e.Property(x => x.Terms).HasMaxLength(4000);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.ActivatedBy).HasMaxLength(200);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ContractNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasIndex(x => new { x.TenantId, x.CustomerId });
            e.HasMany(x => x.Lines).WithOne(l => l.Contract).HasForeignKey(l => l.ContractId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalContractLine>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Basis).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.EquipmentId, x.PlannedFrom, x.PlannedTo });
        });
        modelBuilder.Entity<RentalContractChange>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ContractId });
        });
        modelBuilder.Entity<RentalHandover>(e =>
        {
            e.Property(x => x.HandoverNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.SiteLocation).HasMaxLength(300);
            e.Property(x => x.CounterpartyName).HasMaxLength(200);
            e.Property(x => x.CounterpartyIdNumber).HasMaxLength(50);
            e.Property(x => x.CounterpartyPhone).HasMaxLength(30);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.HandoverNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ContractId });
            e.HasMany(x => x.Lines).WithOne(l => l.Handover).HasForeignKey(l => l.HandoverId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalHandoverLine>(e =>
        {
            e.Property(x => x.Condition).HasMaxLength(16).IsRequired();
            e.Property(x => x.ConditionNotes).HasMaxLength(500);
            e.Property(x => x.Accessories).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.ContractLineId });
        });
        modelBuilder.Entity<RentalChargeType>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.RevenueAccountCode).HasMaxLength(32);
            e.Property(x => x.DefaultTaxTreatment).HasMaxLength(16).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<RentalCharge>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300).IsRequired();
            e.Property(x => x.TaxTreatment).HasMaxLength(16);
            e.Property(x => x.SourceType).HasMaxLength(32).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.WaiveReason).HasMaxLength(500);
            e.Property(x => x.WaivedBy).HasMaxLength(200);
            e.Property(x => x.ApprovedBy).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ContractId, x.Status });
        });
        modelBuilder.Entity<RentalBilling>(e =>
        {
            e.Property(x => x.BillingNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.InvoiceNumber).HasMaxLength(50);
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.BillingNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ContractId });
            e.HasMany(x => x.Lines).WithOne(l => l.Billing).HasForeignKey(l => l.BillingId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalTransportJob>(e =>
        {
            e.Property(x => x.JobNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Mode).HasMaxLength(16).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.FromLocation).HasMaxLength(300);
            e.Property(x => x.ToLocation).HasMaxLength(300);
            e.Property(x => x.VehicleDescription).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CompletedBy).HasMaxLength(200);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.JobNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ContractId });
            e.HasMany(x => x.Lines).WithOne(l => l.Job).HasForeignKey(l => l.JobId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalDeposit>(e =>
        {
            e.Property(x => x.ReceiptVoucherNumber).HasMaxLength(50);
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ContractId, x.Status });
            e.HasMany(x => x.Settlements).WithOne(s => s.Deposit).HasForeignKey(s => s.DepositId).OnDelete(DeleteBehavior.Cascade);
        });
        // T1: كشوف الساعات، والكشف فريد برقمه، ويُستعلم بالسطر وفترته
        modelBuilder.Entity<RentalContract>().Property(x => x.BillingMode).HasMaxLength(16).IsRequired().HasDefaultValue(RentalBillingModes.Time);
        modelBuilder.Entity<RentalContractLine>().Property(x => x.StandbyPercent).HasDefaultValue(100m);
        modelBuilder.Entity<RentalSettings>().Property(x => x.DefaultBillingMode).HasMaxLength(16).IsRequired().HasDefaultValue(RentalBillingModes.Timesheet);
        modelBuilder.Entity<RentalSettings>().Property(x => x.RequireTimesheetPhoto).HasDefaultValue(true);
        modelBuilder.Entity<RentalTimesheet>(e =>
        {
            e.Property(x => x.TimesheetNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.ClientApproverName).HasMaxLength(200);
            e.Property(x => x.ClientApproverTitle).HasMaxLength(150);
            e.Property(x => x.RejectReason).HasMaxLength(500);
            e.Property(x => x.SubmittedBy).HasMaxLength(200);
            e.Property(x => x.ApprovedBy).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.TimesheetNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.ContractId, x.Status });
            e.HasIndex(x => new { x.TenantId, x.LineId, x.PeriodFrom, x.PeriodTo });
            e.HasMany(x => x.Days).WithOne(d => d.Timesheet).HasForeignKey(d => d.TimesheetId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<RentalTimesheetDay>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(300);
        });
        modelBuilder.Entity<RentalDepositSettlement>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.InvoiceNumber).HasMaxLength(50);
            e.Property(x => x.VoucherNumber).HasMaxLength(50);
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
        });

        // ورش السيارات (W1): الإعداد سطر للمنشأة (تفرضه الخدمة)، والهيكل فريد إن وُجد، وأمر قائم واحد للمركبة تفرضه الخدمة بقفل صفها
        modelBuilder.Entity<WorkshopStage>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
        });
        modelBuilder.Entity<WorkshopPauseReason>(e =>
        {
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
        });
        modelBuilder.Entity<WorkshopServiceDefinition>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.PricingMethod).HasMaxLength(16).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<InspectionTemplate>(e =>
        {
            e.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(200);
            e.Property(x => x.Usage).HasMaxLength(16).IsRequired();
            e.HasMany(x => x.Items).WithOne(i => i.Template).HasForeignKey(i => i.TemplateId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<InspectionTemplateItem>(e =>
        {
            e.Property(x => x.Section).HasMaxLength(100);
            e.Property(x => x.TextAr).HasMaxLength(300).IsRequired();
            e.Property(x => x.TextEn).HasMaxLength(300);
            e.Property(x => x.ResultType).HasMaxLength(16).IsRequired();
        });
        modelBuilder.Entity<ServiceVehicle>(e =>
        {
            e.Property(x => x.Vin).HasMaxLength(32);
            e.Property(x => x.PlateNumber).HasMaxLength(30);
            e.Property(x => x.Make).HasMaxLength(100).IsRequired();
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.Color).HasMaxLength(50);
            e.Property(x => x.EngineNumber).HasMaxLength(50);
            e.Property(x => x.FuelType).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.HasIndex(x => new { x.TenantId, x.Vin }).IsUnique().HasFilter("[Vin] IS NOT NULL");
            e.HasIndex(x => new { x.TenantId, x.PlateNumber });
        });
        modelBuilder.Entity<WorkshopReception>(e =>
        {
            e.Property(x => x.ReceptionNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.ContactName).HasMaxLength(200);
            e.Property(x => x.ContactPhone).HasMaxLength(30);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ReceptionNumber }).IsUnique();
        });
        modelBuilder.Entity<WorkOrder>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CustomerPhone).HasMaxLength(30);
            e.Property(x => x.PlateSnapshot).HasMaxLength(30);
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.Property(x => x.Priority).HasMaxLength(16).IsRequired();
            e.Property(x => x.Complaint).HasMaxLength(2000);
            e.Property(x => x.Accessories).HasMaxLength(500);
            e.Property(x => x.ServiceAdvisorName).HasMaxLength(200);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.Property(x => x.InvoiceNumber).HasMaxLength(50);
            e.Property(x => x.DeliveredTo).HasMaxLength(200);
            e.Property(x => x.DeliveredBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.VehicleId });
            e.HasIndex(x => new { x.TenantId, x.Status });
            e.HasMany(x => x.DamageMarks).WithOne(d => d.WorkOrder).HasForeignKey(d => d.WorkOrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<WorkOrderStatusHistory>(e =>
        {
            e.Property(x => x.FromStatus).HasMaxLength(24);
            e.Property(x => x.ToStatus).HasMaxLength(24).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(500);
            e.Property(x => x.ChangedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
        });
        modelBuilder.Entity<WorkOrderInspection>(e =>
        {
            e.Property(x => x.Usage).HasMaxLength(16).IsRequired();
            e.Property(x => x.TemplateName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.InspectorName).HasMaxLength(200);
            e.Property(x => x.Summary).HasMaxLength(2000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
            e.HasMany(x => x.Results).WithOne(r => r.Inspection).HasForeignKey(r => r.InspectionId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<WorkOrderInspectionResult>(e =>
        {
            e.Property(x => x.Section).HasMaxLength(100);
            e.Property(x => x.TextAr).HasMaxLength(300).IsRequired();
            e.Property(x => x.TextEn).HasMaxLength(300);
            e.Property(x => x.ResultType).HasMaxLength(16).IsRequired();
            e.Property(x => x.Condition).HasMaxLength(16);
            e.Property(x => x.TextValue).HasMaxLength(500);
            e.Property(x => x.Note).HasMaxLength(500);
        });
        modelBuilder.Entity<WorkOrderLine>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.ApprovalStatus).HasMaxLength(16).IsRequired();
            e.Property(x => x.BillingType).HasMaxLength(16).IsRequired();
            e.Property(x => x.ExecutionStatus).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
        });
        modelBuilder.Entity<WorkOrderEstimate>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.ResponseChannel).HasMaxLength(16);
            e.Property(x => x.RespondedByName).HasMaxLength(200);
            e.Property(x => x.ResponseNotes).HasMaxLength(1000);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.Property(x => x.RecordedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId, x.Version }).IsUnique();
            e.HasMany(x => x.Lines).WithOne(l => l.Estimate).HasForeignKey(l => l.EstimateId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<WorkOrderEstimateLine>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.BillingType).HasMaxLength(16).IsRequired();
            e.Property(x => x.Decision).HasMaxLength(16);
        });
        modelBuilder.Entity<WorkOrderExecutionException>(e =>
        {
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.AuthorizedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.LineId }).IsUnique();
        });
        // الخياطة والتفصيل (المرحلة 1): الرموز والمفاتيح فريدة في نطاقها، والملف الواحد للعميل، ورقم النسخة فريد في ملفها
        modelBuilder.Entity<TailoringGarmentType>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.Category).HasMaxLength(16).IsRequired();
            e.Property(x => x.MeasurementUnit).HasMaxLength(8).IsRequired();
            e.Property(x => x.BasePrice).HasPrecision(18, 2);
            e.Property(x => x.DefaultFabricMeters).HasPrecision(18, 3);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<TailoringMeasurementField>(e =>
        {
            e.Property(x => x.Key).HasMaxLength(48).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.GroupName).HasMaxLength(100);
            e.Property(x => x.MinValue).HasPrecision(18, 3);
            e.Property(x => x.MaxValue).HasPrecision(18, 3);
            e.Property(x => x.InputType).HasMaxLength(16).IsRequired().HasDefaultValue(TailoringOptionInputTypes.Number);
            e.HasIndex(x => new { x.TenantId, x.GarmentTypeId, x.Key }).IsUnique();
        });
        modelBuilder.Entity<TailoringDesignOption>(e =>
        {
            e.Property(x => x.Key).HasMaxLength(48).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.InputType).HasMaxLength(16).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.GarmentTypeId, x.Key }).IsUnique();
        });
        modelBuilder.Entity<TailoringDesignOptionValue>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(48).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.PriceDelta).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.OptionId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<TailoringStage>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.Property(x => x.DefaultPieceRate).HasPrecision(18, 2);
            e.Property(x => x.GarmentTypeIds).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<TailoringSettings>(e => e.Property(x => x.MinAdvancePercent).HasPrecision(5, 2));
        modelBuilder.Entity<TailoringCustomerProfile>(e =>
        {
            e.Property(x => x.Preferences).HasMaxLength(2000);
            e.Property(x => x.Notes).HasMaxLength(2000);
            e.HasIndex(x => new { x.TenantId, x.CustomerId }).IsUnique();
        });
        modelBuilder.Entity<TailoringMeasurementProfile>(e =>
        {
            e.Property(x => x.WearerName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Relation).HasMaxLength(50);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.CustomerId });
        });
        modelBuilder.Entity<TailoringOrder>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CustomerPhone).HasMaxLength(30);
            e.Property(x => x.Priority).HasMaxLength(16).IsRequired();
            e.Property(x => x.Status).HasMaxLength(32).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.AdvanceInvoiceNumber).HasMaxLength(50);
            e.Property(x => x.ConfirmedBy).HasMaxLength(200);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            foreach (var p in new[] { nameof(TailoringOrder.GrossAmount), nameof(TailoringOrder.DiscountTotal), nameof(TailoringOrder.NetTotal),
                nameof(TailoringOrder.VatTotal), nameof(TailoringOrder.GrandTotal), nameof(TailoringOrder.AdvanceAmount), nameof(TailoringOrder.AdvanceNet),
                nameof(TailoringOrder.AdvanceVat), nameof(TailoringOrder.AdvanceRecovered), nameof(TailoringOrder.CloseCostAmount) })
                e.Property<decimal>(p).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.OrderNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status, x.ExpectedDeliveryDate });
        });
        modelBuilder.Entity<TailoringOrderLine>(e =>
        {
            e.Property(x => x.GarmentTypeName).HasMaxLength(150).IsRequired();
            e.Property(x => x.WearerName).HasMaxLength(150);
            e.Property(x => x.MeasurementUnit).HasMaxLength(8);
            e.Property(x => x.DesignJson).IsRequired();
            e.Property(x => x.FabricSource).HasMaxLength(16).IsRequired();
            e.Property(x => x.FabricName).HasMaxLength(200);
            e.Property(x => x.CustomerFabricDescription).HasMaxLength(300);
            e.Property(x => x.CustomerFabricColor).HasMaxLength(100);
            e.Property(x => x.Instructions).HasMaxLength(1000);
            e.Property(x => x.FabricMeters).HasPrecision(18, 3);
            e.Property(x => x.CustomerFabricMeters).HasPrecision(18, 3);
            foreach (var p in new[] { nameof(TailoringOrderLine.FabricUnitPrice), nameof(TailoringOrderLine.BasePrice), nameof(TailoringOrderLine.OptionsPrice),
                nameof(TailoringOrderLine.FabricPrice), nameof(TailoringOrderLine.SuggestedUnitPrice), nameof(TailoringOrderLine.UnitPrice),
                nameof(TailoringOrderLine.DiscountAmount), nameof(TailoringOrderLine.NetAmount), nameof(TailoringOrderLine.VatRate),
                nameof(TailoringOrderLine.VatAmount), nameof(TailoringOrderLine.TotalAmount) })
                e.Property<decimal>(p).HasPrecision(18, 2);
        });
        modelBuilder.Entity<TailoringGarment>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(64).IsRequired();
            e.Property(x => x.Status).HasMaxLength(24).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Status });
        });
        modelBuilder.Entity<TailoringMaterialIssue>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.Property(x => x.TotalCost).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.OrderId });
            e.HasIndex(x => new { x.TenantId, x.Date });
        });
        modelBuilder.Entity<TailoringLaborEntry>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.Date });
        });
        modelBuilder.Entity<TailoringWorkerRate>(e =>
        {
            e.Property(x => x.Rate).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.EmployeeId, x.StageId }).IsUnique();
        });
        modelBuilder.Entity<TailoringDelivery>(e =>
        {
            e.Property(x => x.DeliveryNumber).HasMaxLength(64).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.ReceivedBy).HasMaxLength(200);
            e.Property(x => x.ReceiverPhone).HasMaxLength(50);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.InvoiceNumber).HasMaxLength(64);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            foreach (var p in new[] { nameof(TailoringDelivery.NetAmount), nameof(TailoringDelivery.AdvanceRecovery), nameof(TailoringDelivery.TaxableAmount),
                nameof(TailoringDelivery.VatAmount), nameof(TailoringDelivery.TotalAmount), nameof(TailoringDelivery.CostAmount) })
                e.Property<decimal>(p).HasPrecision(18, 2);
            e.HasIndex(x => new { x.TenantId, x.DeliveryNumber }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.OrderId });
            e.HasIndex(x => new { x.TenantId, x.Date });
        });
        modelBuilder.Entity<TailoringDeliveryPiece>(e =>
        {
            foreach (var p in new[] { nameof(TailoringDeliveryPiece.NetAmount), nameof(TailoringDeliveryPiece.AdvanceRecovery), nameof(TailoringDeliveryPiece.CostAmount) })
                e.Property<decimal>(p).HasPrecision(18, 2);
        });
        modelBuilder.Entity<TailoringStageHistory>(e =>
        {
            e.Property(x => x.FromStatus).HasMaxLength(24);
            e.Property(x => x.ToStatus).HasMaxLength(24).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.ChangedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ChangedAt }); // تقارير الإنتاجية ومدد المراحل بالفترة
        });
        modelBuilder.Entity<TailoringFitting>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Result).HasMaxLength(16);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.Status, x.ScheduledAt });
        });
        modelBuilder.Entity<TailoringModification>(e =>
        {
            e.Property(x => x.Instructions).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(200);
        });
        modelBuilder.Entity<TailoringOrderStatusHistory>(e =>
        {
            e.Property(x => x.FromStatus).HasMaxLength(32);
            e.Property(x => x.ToStatus).HasMaxLength(32).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.ChangedBy).HasMaxLength(200);
        });
        modelBuilder.Entity<TailoringMeasurementVersion>(e =>
        {
            e.Property(x => x.MeasuredByName).HasMaxLength(200);
            e.Property(x => x.Unit).HasMaxLength(8).IsRequired();
            e.Property(x => x.ValuesJson).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ProfileId, x.VersionNo }).IsUnique();
        });

        modelBuilder.Entity<WorkshopWarranty>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.VoidReason).HasMaxLength(500);
            e.HasIndex(x => new { x.TenantId, x.VehicleId });
        });
        modelBuilder.Entity<WorkshopBay>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(32).IsRequired();
            e.Property(x => x.NameAr).HasMaxLength(150).IsRequired();
            e.Property(x => x.NameEn).HasMaxLength(150);
            e.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        });
        modelBuilder.Entity<WorkshopAppointment>(e =>
        {
            e.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            e.Property(x => x.CustomerPhone).HasMaxLength(30);
            e.Property(x => x.VehicleDescription).HasMaxLength(200);
            e.Property(x => x.Complaint).HasMaxLength(2000);
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ScheduledAt });
        });
        modelBuilder.Entity<WorkshopFollowUp>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(24).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Outcome).HasMaxLength(1000);
            e.Property(x => x.CompletedBy).HasMaxLength(200);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.Status, x.DueDate });
        });
        modelBuilder.Entity<WorkOrderTimeLog>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
            // سجل مفتوح واحد للفني
            e.HasIndex(x => new { x.TenantId, x.EmployeeId }).IsUnique().HasFilter("[EndedAt] IS NULL").HasDatabaseName("IX_WorkOrderTimeLog_TenantId_EmployeeId_Open");
        });
        modelBuilder.Entity<WorkOrderPartReservation>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.ProductId, x.WarehouseId, x.Status });
        });
        modelBuilder.Entity<WorkOrderPartIssue>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
        });
        modelBuilder.Entity<WorkOrderExternalService>(e =>
        {
            e.Property(x => x.Description).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
            e.Property(x => x.CancelReason).HasMaxLength(500);
            e.Property(x => x.CreatedBy).HasMaxLength(200);
            e.HasIndex(x => new { x.TenantId, x.WorkOrderId });
        });
        modelBuilder.Entity<WorkOrderDamageMark>(e =>
        {
            e.Property(x => x.Area).HasMaxLength(100).IsRequired();
            e.Property(x => x.DamageType).HasMaxLength(16).IsRequired();
            e.Property(x => x.Severity).HasMaxLength(16).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);
        });

        // سجل التكلفة المعيارية لساعة الموظف بغرضه: سطر واحد للموظف والغرض في اليوم
        modelBuilder.Entity<EmployeeStandardCostRate>(e =>
        {
            e.Property(r => r.Purpose).HasMaxLength(16).IsRequired();
            e.Property(r => r.Notes).HasMaxLength(300);
            e.Property(r => r.CreatedBy).HasMaxLength(200);
            e.HasIndex(r => new { r.TenantId, r.EmployeeId, r.Purpose, r.EffectiveFrom }).IsUnique();
        });

        modelBuilder.Entity<CarStageDefinition>(e =>
        {
            e.ToTable("CarStageDefinition");
            e.HasKey(s => new { s.WorkflowType, s.Id });
            e.Property(s => s.WorkflowType).HasMaxLength(64);
            e.Property(s => s.Id).HasMaxLength(64);
            e.Property(s => s.NameAr).HasMaxLength(200).IsRequired();
            e.Property(s => s.NameEn).HasMaxLength(200).IsRequired();
            e.Property(s => s.DescAr).HasMaxLength(1000).IsRequired();
            e.Property(s => s.DescEn).HasMaxLength(1000).IsRequired();
            e.Property(s => s.Icon).HasMaxLength(100).IsRequired();
            e.Property(s => s.Color).HasMaxLength(50).IsRequired();
            e.HasIndex(s => new { s.WorkflowType, s.Number }).IsUnique();
            e.HasData(CarStageCatalogSeed.All);
        });

        // ---------- المراقبة (مركز المراقبة) ----------
        // سجل التدقيق: أعمدة البحث بطول محدد لتُفهرس، وفهرسا الفترة والكيان لاستعلامات المراقبة وسجل المستند.
        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(a => a.Action).HasMaxLength(100);
            e.Property(a => a.EntityName).HasMaxLength(128);
            e.Property(a => a.EntityId).HasMaxLength(128);
            e.Property(a => a.PerformedBy).HasMaxLength(256);
            e.Property(a => a.ClientIpAddress).HasMaxLength(64);
            e.HasIndex(a => new { a.TenantId, a.Timestamp });
            e.HasIndex(a => new { a.TenantId, a.EntityName, a.EntityId });
        });
        // محاولات الإرسال للهيئة: في قاعدة المنشأة، بلا XML ولا أسرار
        modelBuilder.Entity<ZatcaSubmissionAttempt>(e =>
        {
            e.Property(a => a.InvoiceNumber).HasMaxLength(64);
            e.Property(a => a.DocumentKind).HasMaxLength(32);
            e.Property(a => a.UserName).HasMaxLength(256);
            e.Property(a => a.IssueCodes).HasMaxLength(500);
            e.Property(a => a.Message).HasMaxLength(1000);
            e.Property(a => a.Outcome).HasMaxLength(32);
            e.HasIndex(a => new { a.TenantId, a.AttemptedAt });
            e.HasIndex(a => new { a.TenantId, a.InvoiceId });
        });
        modelBuilder.Entity<MonitoringAlert>(e =>
        {
            e.Property(a => a.RuleKey).HasMaxLength(64);
            e.Property(a => a.Module).HasMaxLength(32);
            e.Property(a => a.Fingerprint).HasMaxLength(200);
            e.Property(a => a.SourceType).HasMaxLength(32);
            e.Property(a => a.SourceNumber).HasMaxLength(64);
            e.Property(a => a.ParamsJson).HasMaxLength(1000);
            e.Property(a => a.AssignedToName).HasMaxLength(256);
            e.Property(a => a.ResolvedByName).HasMaxLength(256);
            e.Property(a => a.Severity).HasMaxLength(16);
            e.Property(a => a.Status).HasMaxLength(16);
            e.HasIndex(a => new { a.TenantId, a.Fingerprint }).IsUnique();
            e.HasIndex(a => new { a.TenantId, a.Status, a.LastDetectedAt });
        });
        modelBuilder.Entity<MonitoringAlertEvent>(e =>
        {
            e.Property(a => a.Action).HasMaxLength(32);
            e.Property(a => a.Note).HasMaxLength(1000);
            e.Property(a => a.UserName).HasMaxLength(256);
            e.HasIndex(a => new { a.TenantId, a.AlertId, a.At });
        });
        modelBuilder.Entity<MonitoringCheckRun>(e =>
        {
            e.Property(r => r.Status).HasMaxLength(16);
            e.Property(r => r.RunByName).HasMaxLength(256);
            e.Property(r => r.Error).HasMaxLength(500);
            e.HasIndex(r => new { r.TenantId, r.StartedAt });
        });
        // تكامل العنوان الوطني (سبل) المركزي: على مستوى المنصة في القاعدة المشتركة وحدها، بلا مرشّح منشأة (الهجرة NationalAddressIntegration)
        modelBuilder.Entity<NationalAddressPlatformSettings>(e =>
        {
            e.ToTable("NationalAddressPlatformSettings");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.ApprovalReference).HasMaxLength(200);
            e.Property(s => s.ApprovalNotes).HasMaxLength(1000);
            e.Property(s => s.UpdatedByName).HasMaxLength(256);
        });
        modelBuilder.Entity<NationalAddressTenantSettings>(e =>
        {
            e.ToTable("NationalAddressTenantSettings");
            e.HasKey(s => s.TenantId);
            e.Property(s => s.TenantId).ValueGeneratedNever();
        });
        modelBuilder.Entity<NationalAddressUsageDay>(e =>
        {
            e.ToTable("NationalAddressUsageDay");
            e.HasKey(u => new { u.TenantId, u.Day });
            e.Property(u => u.Day).HasColumnType("date");
            e.HasIndex(u => u.Day);
        });
        // على مستوى المنصة (القاعدة المشتركة وحدها، بلا مرشّح منشأة): الدخول وأخطاء الخادم وفحوص المنصة
        modelBuilder.Entity<LoginEvent>(e =>
        {
            e.ToTable("LoginEvent");
            e.HasKey(l => l.Id);
            e.Property(l => l.Identifier).HasMaxLength(128).IsRequired();
            e.Property(l => l.IpAddress).HasMaxLength(64);
            e.Property(l => l.UserAgent).HasMaxLength(256);
            e.Property(l => l.Outcome).HasMaxLength(32);
            e.HasIndex(l => l.OccurredAt);
            e.HasIndex(l => new { l.TenantId, l.OccurredAt });
        });
        modelBuilder.Entity<ApiErrorLog>(e =>
        {
            e.ToTable("ApiErrorLog");
            e.HasKey(l => l.Id);
            e.Property(l => l.TraceId).HasMaxLength(64).IsRequired();
            e.Property(l => l.Method).HasMaxLength(10).IsRequired();
            e.Property(l => l.Path).HasMaxLength(256).IsRequired();
            e.Property(l => l.ExceptionType).HasMaxLength(256).IsRequired();
            e.Property(l => l.Source).HasMaxLength(256);
            e.Property(l => l.Message).HasMaxLength(500);
            e.HasIndex(l => l.OccurredAt);
            e.HasIndex(l => new { l.TenantId, l.OccurredAt });
            e.HasIndex(l => l.TraceId);
        });
        modelBuilder.Entity<PlatformCheckRun>(e =>
        {
            e.ToTable("PlatformCheckRun");
            e.HasKey(r => r.Id);
            e.Property(r => r.Status).HasMaxLength(16).IsRequired();
            e.Property(r => r.RunByName).HasMaxLength(256).IsRequired();
            e.Property(r => r.Error).HasMaxLength(500);
            e.HasIndex(r => r.StartedAt);
        });

        // إدارة التخزين والأرشفة (مستوى المنصة، في قاعدة الدليل)
        modelBuilder.Entity<StorageProviderConfig>(e =>
        {
            e.ToTable("StorageProvider");
            e.HasKey(p => p.Id);
            e.Property(p => p.Name).HasMaxLength(100).IsRequired();
            e.Property(p => p.Kind).HasMaxLength(16).IsRequired();
            e.Property(p => p.Endpoint).HasMaxLength(400);
            e.Property(p => p.Bucket).HasMaxLength(100);
            e.Property(p => p.Region).HasMaxLength(50);
            e.Property(p => p.AccessKeyProtected).HasMaxLength(2000);
            e.Property(p => p.SecretKeyProtected).HasMaxLength(2000);
            e.Property(p => p.LastTestMessage).HasMaxLength(300);
        });
        modelBuilder.Entity<TenantStorageQuota>(e =>
        {
            e.ToTable("TenantStorageQuota");
            e.HasKey(q => q.TenantId);
            e.Property(q => q.TenantId).ValueGeneratedNever();
        });
        modelBuilder.Entity<StoredFile>(e =>
        {
            e.ToTable("StoredFile");
            e.HasKey(f => f.Id);
            e.Property(f => f.Id).ValueGeneratedNever();
            e.Property(f => f.Source).HasMaxLength(32).IsRequired();
            e.Property(f => f.OwnerType).HasMaxLength(64).IsRequired();
            e.Property(f => f.Category).HasMaxLength(32).IsRequired();
            e.Property(f => f.FileName).HasMaxLength(200).IsRequired();
            e.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
            e.Property(f => f.Checksum).HasMaxLength(64).IsRequired();
            e.Property(f => f.StorageProvider).HasMaxLength(32).IsRequired();
            e.Property(f => f.StorageKey).HasMaxLength(400).IsRequired();
            e.Property(f => f.UploadedBy).HasMaxLength(200);
            e.Property(f => f.DeletedBy).HasMaxLength(200);
            e.Property(f => f.Health).HasMaxLength(16).IsRequired();
            e.Property(f => f.MoveTarget).HasMaxLength(32);
            e.Property(f => f.MoveError).HasMaxLength(300);
            e.HasIndex(f => new { f.TenantId, f.CreatedAt });
            e.HasIndex(f => f.StorageProvider);
            e.HasIndex(f => f.MoveTarget).HasFilter("[MoveTarget] IS NOT NULL");
            e.HasIndex(f => f.DeletedAt).HasFilter("[DeletedAt] IS NOT NULL");
        });
        modelBuilder.Entity<StorageOperationLog>(e =>
        {
            e.ToTable("StorageOperationLog");
            e.HasKey(l => l.Id);
            e.Property(l => l.Action).HasMaxLength(32).IsRequired();
            e.Property(l => l.FileName).HasMaxLength(200);
            e.Property(l => l.Provider).HasMaxLength(32);
            e.Property(l => l.UserName).HasMaxLength(200);
            e.Property(l => l.Message).HasMaxLength(500);
            e.HasIndex(l => l.OccurredAt);
            e.HasIndex(l => new { l.TenantId, l.OccurredAt });
        });
        modelBuilder.Entity<StorageSettings>(e =>
        {
            e.ToTable("StorageSettings");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever();
            e.Property(s => s.LocalRootPath).HasMaxLength(400);
        });

        // القيم المعدّدة كنصوص مقروءة في قاعدة البيانات.
        foreach (var et in modelBuilder.Model.GetEntityTypes())
            foreach (var p in et.GetProperties())
            {
                var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
                if (t.IsEnum) p.SetProviderClrType(typeof(string));
            }

        // الدخول يبحث بالبريد أو الجوال عبر كل المنشآت، والفهرس المركّب (TenantId, Email) لا يخدم هذا البحث.
        modelBuilder.Entity<User>().HasIndex(u => u.Email);
        modelBuilder.Entity<User>().HasIndex(u => u.Phone);

        modelBuilder.Entity<Account>().Ignore(a => a.Children);

        // الصلاحيات: رمز الدور فريد في المنشأة، وسجل التغييرات يُقرأ بالأحدث أولاً
        modelBuilder.Entity<RoleDefinition>(e =>
        {
            e.Property(r => r.Code).HasMaxLength(64).IsRequired();
            e.Property(r => r.NameAr).HasMaxLength(200).IsRequired();
            e.Property(r => r.NameEn).HasMaxLength(200).IsRequired();
            e.Property(r => r.Description).HasMaxLength(1000);
            e.Property(r => r.UpdatedBy).HasMaxLength(256);
            e.HasIndex(r => new { r.TenantId, r.Code }).IsUnique();
        });
        modelBuilder.Entity<PermissionChangeLog>(e =>
        {
            e.Property(l => l.ChangedByName).HasMaxLength(256);
            e.Property(l => l.TargetType).HasMaxLength(16);
            e.Property(l => l.TargetId).HasMaxLength(64);
            e.Property(l => l.TargetName).HasMaxLength(256);
            e.Property(l => l.Permission).HasMaxLength(128);
            e.Property(l => l.OldValue).HasMaxLength(1000);
            e.Property(l => l.NewValue).HasMaxLength(1000);
            e.HasIndex(l => new { l.TenantId, l.Timestamp });
        });
        modelBuilder.Entity<UserRolePermission>().Property(p => p.Scope).HasDefaultValue(DataScope.All);
        modelBuilder.Entity<EmployeeDocument>(e =>
        {
            e.Property(d => d.Type).HasMaxLength(80).IsRequired();
            e.Property(d => d.Name).HasMaxLength(150).IsRequired();
            e.Property(d => d.Number).HasMaxLength(100);
            e.Property(d => d.Issuer).HasMaxLength(150);
            e.Property(d => d.Notes).HasMaxLength(1000);
            e.HasIndex(d => new { d.TenantId, d.EmployeeId, d.ExpiryDate });
        });
        modelBuilder.Entity<EmployeeJobTransaction>(e =>
        {
            e.Property(t => t.Type).HasMaxLength(24).IsRequired();
            e.Property(t => t.PreviousDepartment).HasMaxLength(200);
            e.Property(t => t.Department).HasMaxLength(200);
            e.Property(t => t.PreviousBranch).HasMaxLength(200);
            e.Property(t => t.Branch).HasMaxLength(200);
            e.Property(t => t.PreviousManager).HasMaxLength(250);
            e.Property(t => t.Manager).HasMaxLength(250);
            e.Property(t => t.PreviousJobTitle).HasMaxLength(150);
            e.Property(t => t.JobTitle).HasMaxLength(150);
            e.Property(t => t.Reason).HasMaxLength(500).IsRequired();
            e.Property(t => t.Notes).HasMaxLength(1000);
            e.HasIndex(t => new { t.TenantId, t.EmployeeId, t.EffectiveDate });
        });
        modelBuilder.Entity<EmployeeCustody>(e =>
        {
            e.Property(c => c.Type).HasMaxLength(80).IsRequired();
            e.Property(c => c.Name).HasMaxLength(150).IsRequired();
            e.Property(c => c.SerialNumber).HasMaxLength(100);
            e.Property(c => c.ConditionAtIssue).HasMaxLength(300);
            e.Property(c => c.ConditionAtReturn).HasMaxLength(300);
            e.Property(c => c.Notes).HasMaxLength(1000);
            e.Property(c => c.Status).HasMaxLength(16).IsRequired();
            e.HasIndex(c => new { c.TenantId, c.EmployeeId, c.Status, c.IssuedAt });
            e.HasIndex(c => new { c.TenantId, c.SerialNumber }).IsUnique()
                .HasFilter("[Status] = 'active' AND [SerialNumber] IS NOT NULL");
        });
        modelBuilder.Entity<EmployeeVehicleAssignment>(e =>
        {
            e.Property(v => v.PlateNumber).HasMaxLength(20).IsRequired();
            e.Property(v => v.Vin).HasMaxLength(17);
            e.Property(v => v.Make).HasMaxLength(100).IsRequired();
            e.Property(v => v.Model).HasMaxLength(100).IsRequired();
            e.Property(v => v.Notes).HasMaxLength(1000);
            e.Property(v => v.OdometerAtAssignment).HasPrecision(12, 1);
            e.Property(v => v.OdometerAtReturn).HasPrecision(12, 1);
            e.HasIndex(v => new { v.TenantId, v.EmployeeId, v.AssignedAt });
            e.HasIndex(v => new { v.TenantId, v.PlateNumber }).IsUnique().HasFilter("[ReturnedAt] IS NULL");
            e.HasIndex(v => new { v.TenantId, v.EmployeeId }).IsUnique().HasFilter("[ReturnedAt] IS NULL");
        });
        modelBuilder.Entity<EmployeeCompensationHistory>(e =>
        {
            e.Property(h => h.Reason).HasMaxLength(500).IsRequired();
            e.Property(h => h.Notes).HasMaxLength(1000);
            e.HasIndex(h => new { h.TenantId, h.EmployeeId, h.EffectiveFrom }).IsUnique();
        });
        modelBuilder.Entity<PayrollRun>(e =>
        {
            e.Property(r => r.DisbursementVersion).IsConcurrencyToken();
        });
        modelBuilder.Entity<HrPayrollSettings>(e =>
        {
            e.Property(s => s.OvertimeBasicPremiumPercent).HasPrecision(6, 2);
            e.Property(s => s.Notes).HasMaxLength(1000);
            e.HasIndex(s => new { s.TenantId, s.EffectiveFrom }).IsUnique();
        });
        modelBuilder.Entity<PayrollDisbursement>(e =>
        {
            e.Property(d => d.DisbursementNumber).HasMaxLength(50).IsRequired();
            e.Property(d => d.EmployeeCode).HasMaxLength(50).IsRequired();
            e.Property(d => d.EmployeeName).HasMaxLength(200).IsRequired();
            e.Property(d => d.PaymentMethodCode).HasMaxLength(50).IsRequired();
            e.Property(d => d.PaymentAccountCode).HasMaxLength(50).IsRequired();
            e.Property(d => d.Reference).HasMaxLength(100);
            e.Property(d => d.Notes).HasMaxLength(1000);
            e.Property(d => d.Status).HasMaxLength(20).IsRequired();
            e.Property(d => d.Amount).HasPrecision(18, 2);
            e.HasIndex(d => new { d.TenantId, d.DisbursementNumber }).IsUnique();
            e.HasIndex(d => new { d.TenantId, d.PayrollRunId, d.EmployeeId, d.Status });
            e.HasOne(d => d.PayrollRun).WithMany(r => r.Disbursements).HasForeignKey(d => d.PayrollRunId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(d => d.Employee).WithMany().HasForeignKey(d => d.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ScreenPermissionItem>().Property(p => p.Actions).HasMaxLength(1000);

        foreach (var (dep, fk, principal) in References)
            modelBuilder.Entity(dep).HasOne(principal).WithMany().HasForeignKey(fk).OnDelete(DeleteBehavior.Restrict);

        // مراجع الحسابات بالمعرّف الثابت (docs/accountid-migration): علاقة مركبة (TenantId, XAccountId) ← Account(TenantId, Id)
        // فلا يُربط سجل بحساب منشأة أخرى. الحقل nullable أثناء الانتقال؛ الرمز القديم باقٍ للعرض.
        modelBuilder.Entity<Account>().HasAlternateKey(nameof(BaseEntity.TenantId), nameof(BaseEntity.Id));
        // فئة الأصل الثابت لها مجمع إهلاك واحد ومصروف إهلاك واحد (FixedAssetAccounts): ضمان أخير ضد التكرار مع التزامن.
        // النوع والوسم نصّان بلا طول (nvarchar(max)) فيُستخدمان في المرشّح لا في مفتاح الفهرس.
        modelBuilder.Entity<Account>().HasIndex(a => new { a.TenantId, a.LinkedEntityId }, "IX_Account_FixedAssetCategory_Accumulated").IsUnique()
            .HasFilter("[LinkedEntityType] = N'FixedAssetAccount' AND [Type] = N'Asset'");
        modelBuilder.Entity<Account>().HasIndex(a => new { a.TenantId, a.LinkedEntityId }, "IX_Account_FixedAssetCategory_Expense").IsUnique()
            .HasFilter("[LinkedEntityType] = N'FixedAssetAccount' AND [Type] = N'Expense'");
        foreach (var reference in AccountReferences.All)
            foreach (var type in modelBuilder.Model.GetEntityTypes()
                         .Where(t => !t.IsOwned() && t.BaseType == null && reference.Entity.IsAssignableFrom(t.ClrType)).ToList())
                modelBuilder.Entity(type.ClrType).HasOne(typeof(Account)).WithMany()
                    .HasForeignKey(nameof(BaseEntity.TenantId), reference.IdProperty)
                    .HasPrincipalKey(nameof(BaseEntity.TenantId), nameof(BaseEntity.Id))
                    .OnDelete(DeleteBehavior.Restrict);

        foreach (var (entity, prop) in UniquePerTenant)
            modelBuilder.Entity(entity).HasIndex(nameof(BaseEntity.TenantId), prop).IsUnique();

        // الأصل لا يُرحَّل إهلاكه مرتين لنفس الفترة (ضمان على مستوى قاعدة البيانات).
        modelBuilder.Entity<FixedAssetDepreciation>()
            .HasIndex(d => new { d.TenantId, d.FixedAssetId, d.Period }).IsUnique();

        // عملية تم الواحدة لا تُنشئ مصروفها مرتين (ضمان على مستوى قاعدة البيانات).
        modelBuilder.Entity<AdditionalChargeLine>()
            .HasIndex(l => new { l.TenantId, l.TammOperationId }).IsUnique().HasFilter("[TammOperationId] IS NOT NULL");
        modelBuilder.Entity<AdditionalChargeLine>().HasIndex(l => new { l.TenantId, l.DocumentType, l.DocumentId });
        modelBuilder.Entity<AdditionalChargeAllocation>().HasIndex(a => new { a.TenantId, a.VehicleId });

        // حجز فعّال واحد لكل سيارة، وصف إعدادات واحد لكل منشأة.
        modelBuilder.Entity<VehicleReservation>()
            .HasIndex(r => new { r.TenantId, r.VehicleId }).IsUnique().HasFilter("[Status] = N'Active'");
        modelBuilder.Entity<CarShowroomSettings>().HasIndex(s => s.TenantId).IsUnique();
        modelBuilder.Entity<AccountingSettings>().HasIndex(s => s.TenantId).IsUnique();
        modelBuilder.Entity<VatRateConfiguration>(e =>
        {
            e.Property(x => x.Rate).HasPrecision(9, 4);
            e.HasIndex(x => new { x.TenantId, x.EffectiveFrom }).IsUnique();
        });
        // بيع نقطة البيع الواحد لا يُسجَّل مرتين عند إعادة إرساله (أوف لاين أو بعد مهلة).
        modelBuilder.Entity<PosTransaction>().Property(t => t.ClientReference).HasMaxLength(64);
        modelBuilder.Entity<PosTransaction>().HasIndex(t => new { t.TenantId, t.ClientReference }).IsUnique().HasFilter("[ClientReference] IS NOT NULL");
        // نقاط الولاء المعلّقة: الإتاحة بحسب الموعد، والسحب بالفاتورة
        modelBuilder.Entity<LoyaltyPointEntry>().HasIndex(e => new { e.TenantId, e.Status, e.AvailableAt });
        // قيد معلّق واحد لكل فاتورة
        modelBuilder.Entity<LoyaltyPointEntry>().HasIndex(e => new { e.TenantId, e.TransactionId }).IsUnique();
        modelBuilder.Entity<LoyaltyPointEntry>().Property(e => e.RowVersion).IsRowVersion();
        modelBuilder.Entity<CustomerLoyalty>().Property(l => l.RowVersion).IsRowVersion();
        modelBuilder.Entity<PosCashMovement>().Property(m => m.ClientReference).HasMaxLength(64);
        modelBuilder.Entity<PosCashMovement>().HasIndex(m => new { m.TenantId, m.ClientReference }).IsUnique().HasFilter("[ClientReference] IS NOT NULL");

        // واتساب: ربط واحد لكل منشأة، والرقم لا يُربط بمنشأتين (يُفحص في الدليل حيث تجتمع المنشآت كلها).
        modelBuilder.Entity<TenantWhatsAppIntegration>(e =>
        {
            e.Property(i => i.Provider).HasMaxLength(32);
            e.Property(i => i.BusinessId).HasMaxLength(64);
            e.Property(i => i.WabaId).HasMaxLength(64);
            e.Property(i => i.PhoneNumberId).HasMaxLength(64);
            e.Property(i => i.DisplayPhoneNumber).HasMaxLength(32);
            e.Property(i => i.VerifiedName).HasMaxLength(256);
            e.Property(i => i.QualityRating).HasMaxLength(32);
            e.Property(i => i.MessagingLimit).HasMaxLength(64);
            e.Property(i => i.InvoiceTemplateName).HasMaxLength(512);
            e.Property(i => i.InvoiceTemplateLanguage).HasMaxLength(16);
            e.Property(i => i.InvoiceTemplateStatus).HasMaxLength(32);
            e.Property(i => i.LastError).HasMaxLength(1000);
            e.Property(i => i.Status).HasMaxLength(32);
            e.HasIndex(i => i.TenantId).IsUnique();
            e.HasIndex(i => i.PhoneNumberId).IsUnique().HasFilter($"[Status] <> N'{nameof(WhatsAppIntegrationStatus.Disconnected)}'");
        });
        modelBuilder.Entity<WhatsAppInvoiceTemplate>(e =>
        {
            e.Property(t => t.Name).HasMaxLength(512);
            e.Property(t => t.Language).HasMaxLength(16);
            e.Property(t => t.Body).HasMaxLength(1024);
            e.Property(t => t.Footer).HasMaxLength(60);
            e.Property(t => t.VariableKeys).HasMaxLength(512);
            e.Property(t => t.Status).HasMaxLength(32);
            e.Property(t => t.Reason).HasMaxLength(1000);
            e.Property(t => t.CreatedByName).HasMaxLength(256);
            e.HasIndex(t => new { t.TenantId, t.Name, t.Language }).IsUnique();
        });
        // سجل الإرسال: المفتاح يمنع تكرار الطلب، والفهرس المرشَّح يمنع إرسالين متزامنين للمستند نفسه إلى الرقم نفسه.
        modelBuilder.Entity<WhatsAppMessage>(e =>
        {
            e.Property(m => m.DocumentType).HasMaxLength(64);
            e.Property(m => m.DocumentNumber).HasMaxLength(64);
            e.Property(m => m.RecipientPhone).HasMaxLength(20);
            e.Property(m => m.TemplateName).HasMaxLength(512);
            e.Property(m => m.TemplateLanguage).HasMaxLength(16);
            e.Property(m => m.MediaId).HasMaxLength(128);
            e.Property(m => m.FileName).HasMaxLength(256);
            e.Property(m => m.ProviderMessageId).HasMaxLength(256);
            e.Property(m => m.ErrorCode).HasMaxLength(32);
            e.Property(m => m.ErrorMessage).HasMaxLength(1000);
            e.Property(m => m.IdempotencyKey).HasMaxLength(64);
            e.Property(m => m.CreatedByName).HasMaxLength(256);
            e.Property(m => m.PricingCategory).HasMaxLength(32);
            e.Property(m => m.Kind).HasMaxLength(32);
            e.Property(m => m.Status).HasMaxLength(32);
            e.HasIndex(m => new { m.TenantId, m.IdempotencyKey }).IsUnique();
            e.HasIndex(m => new { m.TenantId, m.ProviderMessageId }).IsUnique().HasFilter("[ProviderMessageId] IS NOT NULL");
            e.HasIndex(m => new { m.TenantId, m.DocumentType, m.DocumentId });
            e.HasIndex(m => new { m.TenantId, m.DocumentType, m.DocumentId, m.RecipientPhone }).IsUnique()
                .HasFilter($"[Status] = N'{nameof(WhatsAppMessageStatus.Sending)}' AND [DocumentId] IS NOT NULL");
        });

        // قيد فعّال واحد لكل مستند مصدر (ضمان على مستوى قاعدة البيانات): المعكوس خارج الشرط فيُعاد ترحيل المستند بعد عكس قيده.
        // المصادر التي يحق لها أكثر من قيد (إعادة التقييم، العكس، سندات المعرض...) خارج القائمة.
        modelBuilder.Entity<JournalEntry>().Property(e => e.SourceType).HasMaxLength(64);
        modelBuilder.Entity<JournalEntry>().Property(e => e.Status).HasMaxLength(32);
        modelBuilder.Entity<JournalEntry>()
            .HasIndex(e => new { e.TenantId, e.SourceType, e.SourceReferenceId }).IsUnique()
            .HasFilter("[Status] = N'Posted' AND [SourceReferenceId] IS NOT NULL AND [SourceType] IN (" + string.Join(", ", SingleEntrySources.Select(s => $"N'{s}'")) + ")");
        // قيد عكسي واحد لكل قيد أصلي: طلبا عكس متزامنان لا ينشئان قيدين (الثاني تعارض فريد ← 409)
        modelBuilder.Entity<JournalEntry>()
            .HasIndex(e => new { e.TenantId, e.SourceReferenceId }).IsUnique()
            .HasFilter("[SourceType] = N'reversal' AND [SourceReferenceId] IS NOT NULL");

        // المصروف المدفوع مقدماً لا يُطفأ مرتين للشهر نفسه (ضمان على مستوى قاعدة البيانات).
        modelBuilder.Entity<PrepaidExpenseAmortization>()
            .HasIndex(a => new { a.TenantId, a.PrepaidExpenseId, a.Period }).IsUnique();

        // الأرصدة والمخزون: تعارض التزامن يُرفض (ويُعاد تنفيذ المعاملة) بدل أن يُكتب رصيد فوق رصيد
        modelBuilder.Entity<Account>().Property(a => a.RowVersion).IsRowVersion();
        modelBuilder.Entity<Product>().Property(p => p.RowVersion).IsRowVersion();
        // فهرس آمن للأعمدة النصية غير المحدودة: مفتاح قصير محسوب، مع مقارنة Barcode الأصلية للتحقق الدقيق.
        // بلا مرشح: مرشح على [Barcode] لا يطابقه استعلام يرشّح بالمفتاح وحده فيُمسح الجدول، والمرشح على العمود المحسوب غير مسموح.
        modelBuilder.Entity<Product>().Property(p => p.BarcodeLookupKey)
            .HasMaxLength(450).HasComputedColumnSql("CONVERT(nvarchar(450), LEFT([Barcode], 450))", stored: true);
        modelBuilder.Entity<Product>().HasIndex(p => new { p.TenantId, p.BarcodeLookupKey });
        // فهارس مسارات القراءة الكثيفة (أُثبتت بخطط التنفيذ الفعلية): طبقات FIFO وتاريخ الصنف تُقرأ مع كل حركة مخزون،
        // وحركات المستند عند إلغاء ترحيله
        modelBuilder.Entity<StockMovement>().HasIndex(m => new { m.TenantId, m.ItemId, m.Date, m.CreatedAt });
        modelBuilder.Entity<StockMovement>().HasIndex(m => new { m.TenantId, m.SourceId }).HasFilter("[SourceId] IS NOT NULL");
        // قوائم فواتير المبيعات والمشتريات (الأحدث بالتاريخ ثم الرقم)، وفواتير الطرف للكشوف والأعمار
        foreach (var t in new[] { typeof(SalesInvoice), typeof(PurchaseInvoice) })
        {
            modelBuilder.Entity(t).HasIndex(nameof(InvoiceBase.TenantId), nameof(InvoiceBase.IssueDate), nameof(InvoiceBase.InvoiceNumber), nameof(BaseEntity.Id))
                .IsDescending(false, true, true, true);
            modelBuilder.Entity(t).HasIndex(nameof(InvoiceBase.TenantId), nameof(InvoiceBase.PartyId), nameof(InvoiceBase.IssueDate));
        }
        // مرتجعات الفاتورة تُقرأ من كل جداول InvoiceBase
        modelBuilder.Entity<InvoiceBase>().HasIndex(i => new { i.TenantId, i.OriginalInvoiceId }).HasFilter("[OriginalInvoiceId] IS NOT NULL");
        // استبعاد الفواتير المعلّقة للاعتماد داخل كل قائمة فواتير
        modelBuilder.Entity<ApprovalRequest>().HasIndex(r => new { r.TenantId, r.DocumentId }).IncludeProperties(r => r.Status);
        // تقوية محرك الاعتماد: قراران متزامنان على الطلب نفسه لا ينجحان معاً، وفهارس صندوق المعتمِد (المعلّق بمعتمده أو دوره)
        modelBuilder.Entity<ApprovalRequest>().Property(r => r.RowVersion).IsRowVersion();
        modelBuilder.Entity<ApprovalRequest>().Property(r => r.Status).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<ApprovalRequest>().Property(r => r.RequiredApproverRole).HasMaxLength(64);
        modelBuilder.Entity<ApprovalRequest>().HasIndex(r => new { r.TenantId, r.Status, r.RequiredApproverUserId });
        modelBuilder.Entity<ApprovalRequest>().HasIndex(r => new { r.TenantId, r.Status, r.RequiredApproverRole });
        modelBuilder.Entity<ApprovalRequest>().HasIndex(r => new { r.TenantId, r.CreatedAt });
        modelBuilder.Entity<ApprovalHistoryItem>().Property(h => h.Action).HasMaxLength(20).IsRequired();
        // متابعة اعتماد المستندات من شاشاتها: سجل واحد لكل مستند، وقوائم «مستنداتي» و«بانتظار اعتمادي»
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.DocumentType).HasMaxLength(64).IsRequired();
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.DocumentNumber).HasMaxLength(100);
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.ScreenId).HasMaxLength(64).IsRequired();
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.Status).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.Url).HasMaxLength(400);
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.RequesterName).HasMaxLength(200);
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.DecidedByName).HasMaxLength(200);
        modelBuilder.Entity<DocumentApprovalTrack>().Property(t => t.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<DocumentApprovalTrack>().HasIndex(t => new { t.TenantId, t.DocumentType, t.DocumentId }).IsUnique();
        modelBuilder.Entity<DocumentApprovalTrack>().HasIndex(t => new { t.TenantId, t.Status, t.ScreenId });
        modelBuilder.Entity<DocumentApprovalTrack>().HasIndex(t => new { t.TenantId, t.RequesterUserId, t.SubmittedAt });
        // الفرز الافتراضي لشبكات الأصناف والعملاء (الأحدث أولاً)
        modelBuilder.Entity<Product>().HasIndex(p => new { p.TenantId, p.CreatedAt, p.Id }).IsDescending(false, true, true);
        modelBuilder.Entity<Customer>().HasIndex(c => new { c.TenantId, c.CreatedAt, c.Id }).IsDescending(false, true, true);
        // العنوان المختصر (مفتاح بحث العميل النقدي المتكرر) ورابط الموقع (الهجرة NationalShortAddressAndShipping)
        modelBuilder.Entity<Customer>(e =>
        {
            e.Property(c => c.ShortAddress).HasMaxLength(16);
            e.Property(c => c.LocationUrl).HasMaxLength(1000);
            e.HasIndex(c => new { c.TenantId, c.ShortAddress });
        });
        modelBuilder.Entity<Supplier>().Property(s => s.ShortAddress).HasMaxLength(16);
        modelBuilder.Entity<BankEntity>().Property(b => b.ShortAddress).HasMaxLength(16);
        modelBuilder.Entity<SalesInvoice>(e =>
        {
            e.Property(i => i.PartyShortAddress).HasMaxLength(16);
            e.Property(i => i.PartyLocationUrl).HasMaxLength(1000);
            e.HasIndex(i => new { i.TenantId, i.PartyShortAddress });
            // لقطة عنوان التوصيل (الهجرة CustomerAddressesAndDeliverySnapshot)
            e.Property(i => i.DeliveryAddress).HasMaxLength(500);
            e.Property(i => i.DeliveryShortAddress).HasMaxLength(16);
            e.Property(i => i.DeliveryBuildingNo).HasMaxLength(10);
            e.Property(i => i.DeliveryStreet).HasMaxLength(200);
            e.Property(i => i.DeliveryDistrict).HasMaxLength(100);
            e.Property(i => i.DeliveryCity).HasMaxLength(100);
            e.Property(i => i.DeliveryPostalCode).HasMaxLength(10);
            e.Property(i => i.DeliveryAdditionalNo).HasMaxLength(10);
            e.Property(i => i.DeliveryLatitude).HasPrecision(9, 6);
            e.Property(i => i.DeliveryLongitude).HasPrecision(9, 6);
            e.Property(i => i.DeliveryLocationUrl).HasMaxLength(1000);
            e.Property(i => i.DeliveryContactName).HasMaxLength(150);
            e.Property(i => i.DeliveryContactPhone).HasMaxLength(30);
            e.Property(i => i.DeliveryVerificationStatus).HasMaxLength(20);
            e.HasIndex(i => new { i.TenantId, i.DeliveryLocationId });
        });
        modelBuilder.Entity<DeliveryNote>().Property(n => n.DeliveryLocationUrl).HasMaxLength(1000);
        // رصيد واحد لكل صنف في كل موقع
        modelBuilder.Entity<WarehouseStock>().Property(s => s.RowVersion).IsRowVersion();
        modelBuilder.Entity<WarehouseStock>().HasIndex(s => new { s.TenantId, s.ItemId, s.WarehouseId }).IsUnique();
        // التشغيلات: رقم فريد لكل صنف، ورصيد واحد لكل تشغيلة في كل موقع (بتزامن كأرصدة المواقع)
        modelBuilder.Entity<ItemBatch>().Property(b => b.BatchNumber).HasMaxLength(64);
        modelBuilder.Entity<ItemBatch>().HasIndex(b => new { b.TenantId, b.ItemId, b.BatchNumber }).IsUnique();
        modelBuilder.Entity<ItemBatch>().HasIndex(b => new { b.TenantId, b.ExpiryDate });
        modelBuilder.Entity<BatchStock>().Property(s => s.RowVersion).IsRowVersion();
        modelBuilder.Entity<BatchStock>().HasIndex(s => new { s.TenantId, s.ItemBatchId, s.WarehouseId }).IsUnique();
        modelBuilder.Entity<BatchStock>().HasIndex(s => new { s.TenantId, s.ItemId, s.WarehouseId });
        modelBuilder.Entity<StockMovementBatch>().HasIndex(b => new { b.TenantId, b.SourceType, b.SourceId });
        modelBuilder.Entity<StockMovementBatch>().Property(b => b.SourceType).HasMaxLength(50);
        modelBuilder.Entity<Product>().Property(p => p.ExpiryAlertDays).HasDefaultValue(30);
        // معامل تحويل الوحدة بدقة أعلى: تغيير وحدة الأساس يقسم معاملات النوع (1 ÷ 12...)
        modelBuilder.Entity<UnitOfMeasure>().Property(u => u.ConversionFactor).HasPrecision(18, 8);
        // دول المنشأة: الرمز الثنائي محفوظ في السجلات (فريد لكل منشأة عبر UniquePerTenant)
        modelBuilder.Entity<Country>(e =>
        {
            e.Property(c => c.Code).HasMaxLength(2).IsRequired();
            e.Property(c => c.Code3).HasMaxLength(3);
            e.Property(c => c.NameAr).HasMaxLength(150).IsRequired();
            e.Property(c => c.NameEn).HasMaxLength(150).IsRequired();
            e.Property(c => c.NationalityAr).HasMaxLength(100);
            e.Property(c => c.NationalityEn).HasMaxLength(100);
            e.Property(c => c.DialCode).HasMaxLength(12);
            e.Property(c => c.CurrencyCode).HasMaxLength(3);
        });
        modelBuilder.Entity<UnitOfMeasure>().Property(u => u.UnitType).HasMaxLength(20).HasDefaultValue(UnitTypes.Count);
        modelBuilder.Entity<InvoiceItemBase>().Property(i => i.VatCategory).HasDefaultValue(VatCategory.Standard);
        modelBuilder.Entity<InvoiceItemBase>().HasIndex(i => i.ProjectResourceId).HasFilter("[ProjectResourceId] IS NOT NULL");
        modelBuilder.Entity<InvoiceItemBase>().HasIndex(i => i.OriginalInvoiceItemId).HasFilter("[OriginalInvoiceItemId] IS NOT NULL");
        // توزيع السند يُقرأ بفاتورته (المرجع بلا قيد لأن الفاتورة في أحد جداول InvoiceBase)
        modelBuilder.Entity<VoucherAllocation>().HasIndex(a => a.InvoiceId);
        // سطور السند المركّب: كشف الطرف وأعمار الديون يبحثان بالحساب، والسداد بالفاتورة
        modelBuilder.Entity<VoucherLine>().HasIndex(l => l.AccountCode);
        modelBuilder.Entity<VoucherLine>().HasIndex(l => l.InvoiceId);
        modelBuilder.Entity<VoucherLine>().Property(l => l.AccountCode).HasMaxLength(64);
        modelBuilder.Entity<VoucherLine>().Property(l => l.AccountName).HasMaxLength(300);
        modelBuilder.Entity<VoucherLine>().Property(l => l.Description).HasMaxLength(500);
        modelBuilder.Entity<VoucherLine>().Property(l => l.InvoiceNumber).HasMaxLength(64);
        modelBuilder.Entity<Product>().Property(p => p.VatCategory).HasDefaultValue(VatCategory.Standard);
        // طبيعة الصنف: الأصناف القائمة «بضاعة»، والقوائم تُصفّى بها
        modelBuilder.Entity<Product>().Property(p => p.ItemType).HasMaxLength(20).HasDefaultValue(ProductItemTypes.Stock);
        modelBuilder.Entity<Product>().HasIndex(p => new { p.TenantId, p.ItemType });
        modelBuilder.Entity<InvoiceItemBase>().Property(i => i.ItemType).HasMaxLength(20);
        // وحدة السطر ومعاملها إلى الأساسية: الأسطر القائمة = 1 (الوحدة الأساسية) فلا يتغير أثرها
        modelBuilder.Entity<InvoiceItemBase>().Property(i => i.UnitFactor).HasPrecision(18, 6).HasDefaultValue(1m);
        // الوحدات البديلة للصنف: تُقرأ وتُحفظ معه، وتُحذف بحذفه
        modelBuilder.Entity<Product>().Property(p => p.SalesUnit).HasMaxLength(50);
        modelBuilder.Entity<ProductUnit>(e =>
        {
            e.Property(u => u.UnitCode).HasMaxLength(50).IsRequired();
            e.Property(u => u.Factor).HasPrecision(18, 6);
            e.Property(u => u.SellingPrice).HasPrecision(18, 4);
            e.Property(u => u.PurchasePrice).HasPrecision(18, 4);
            e.Property(u => u.AllowSale).HasDefaultValue(true);
            e.Property(u => u.AllowPurchase).HasDefaultValue(true);
            e.Property(u => u.IsActive).HasDefaultValue(true);
            e.Property(u => u.Notes).HasMaxLength(500);
            e.HasOne(u => u.Product).WithMany(p => p.Units).HasForeignKey(u => u.ProductId).OnDelete(DeleteBehavior.Cascade);
        });
        // لقطة معامل الوحدة في أسطر المستندات الأخرى (القائمة = 1: الوحدة الأساسية)، ووحدة العدّ في الجرد
        foreach (var t in new[] { typeof(QuotationItem), typeof(CommercialOrderItem), typeof(DeliveryNoteItem), typeof(StockTransferItem) })
            modelBuilder.Entity(t).Property<decimal>("UnitFactor").HasPrecision(18, 6).HasDefaultValue(1m);
        modelBuilder.Entity<InventoryCountLine>(e =>
        {
            e.Property(l => l.CountUnit).HasMaxLength(50);
            e.Property(l => l.CountUnitQuantity).HasPrecision(18, 4);
            e.Property(l => l.CountUnitFactor).HasPrecision(18, 6).HasDefaultValue(1m);
        });
        // باركودات وحدات الصنف: فريدة في المنشأة (والتفرد مع Product.Barcode تفرضه خدمة الأصناف)، وتُحذف بحذف الصنف
        modelBuilder.Entity<ProductUnitBarcode>(e =>
        {
            e.Property(b => b.UnitCode).HasMaxLength(50).IsRequired();
            e.Property(b => b.Barcode).HasMaxLength(64).IsRequired();
            e.Property(b => b.BarcodeType).HasMaxLength(16).IsRequired();
            e.HasOne(b => b.Product).WithMany(p => p.Barcodes).HasForeignKey(b => b.ProductId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(b => new { b.TenantId, b.Barcode }).IsUnique();
            e.HasIndex(b => b.ProductId);
        });
        // مكونات الصنف تُقرأ بمالكها، ويُفحص بها استخدام الصنف مكوّناً
        modelBuilder.Entity<ProductComponent>(e =>
        {
            e.Property(c => c.Kind).HasMaxLength(16).IsRequired();
            e.Property(c => c.Quantity).HasPrecision(18, 6);
            e.Property(c => c.Name).HasMaxLength(200);
            e.Property(c => c.AccountCode).HasMaxLength(32);
            e.HasIndex(c => c.ProductId);
            e.HasIndex(c => c.ComponentProductId);
        });
        modelBuilder.Entity<ProductionOrder>(e =>
        {
            e.Property(o => o.OrderNumber).HasMaxLength(50).IsRequired();
            e.Property(o => o.Status).HasMaxLength(16).IsRequired();
            e.Property(o => o.ProductName).HasMaxLength(300);
            e.Property(o => o.ProductSku).HasMaxLength(100);
            e.Property(o => o.Unit).HasMaxLength(20);
            e.Property(o => o.BatchNumber).HasMaxLength(100);
            e.HasIndex(o => new { o.TenantId, o.Date });
        });
        modelBuilder.Entity<ProjectMaterialIssue>(e =>
        {
            e.Property(i => i.IssueNumber).HasMaxLength(50).IsRequired();
            e.Property(i => i.Status).HasMaxLength(16).IsRequired();
            e.Property(i => i.ReceiverType).HasMaxLength(32).IsRequired();
            e.Property(i => i.ReceiverName).HasMaxLength(200);
            e.Property(i => i.DebitAccountCode).HasMaxLength(50);
            e.HasIndex(i => new { i.TenantId, i.ContractId, i.Status });
            // عهدة سند الاستلام ومرتجعه بمرجع السند (بلا قيد: السند يُحذف وتبقى العهدة الملغاة للتدقيق)
            e.HasIndex(i => new { i.TenantId, i.DeliveryNoteId });
        });
        // سندات استلام المشروع لكل طلب شراء (منع الاستلام المكرر ومتابعة المعلّق)
        modelBuilder.Entity<DeliveryNote>().HasIndex(n => new { n.TenantId, n.RequisitionId });
        modelBuilder.Entity<ProjectMaterialIssueLine>(e =>
        {
            e.Property(l => l.Sku).HasMaxLength(100);
            e.Property(l => l.ItemName).HasMaxLength(300);
            e.Property(l => l.Unit).HasMaxLength(20);
            e.Property(l => l.RowVersion).IsRowVersion();
            e.HasOne(l => l.Issue).WithMany(i => i.Lines).HasForeignKey(l => l.IssueId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => new { l.TenantId, l.BoqItemId });
        });
        modelBuilder.Entity<MaterialRequisition>().Property(r => r.DeliveryLocation).HasMaxLength(20).HasDefaultValue(RequisitionDeliveryLocations.Warehouse);
        modelBuilder.Entity<MaterialRequisition>().HasIndex(r => new { r.TenantId, r.ContractId });
        // مرحلة الطلب: مرجع بلا قيد (كاحتياجات المواد)، والفهرس لحساب ما طُلب لكل مرحلة ولمنع حذف مرحلة لها طلبات
        modelBuilder.Entity<MaterialRequisition>().HasIndex(r => new { r.TenantId, r.PhaseId });
        // القسم ومقدّم الطلب من الموارد البشرية بقيد (لا يُحذف قسم أو موظف عليه طلبات)؛ النصان المنسوخان للقديم والبحث
        modelBuilder.Entity<MaterialRequisition>().HasOne<Department>().WithMany().HasForeignKey(r => r.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MaterialRequisition>().HasOne<Employee>().WithMany().HasForeignKey(r => r.RequestedByEmployeeId).OnDelete(DeleteBehavior.Restrict);
        StockReservationModel.Configure(modelBuilder);
        PurchaseCycleModel.Configure(modelBuilder);
        DeliveryTrackingModel.Configure(modelBuilder);
        InventoryVoucherModel.Configure(modelBuilder);
        PurchaseInvoiceCorrectionModel.Configure(modelBuilder);
        modelBuilder.Entity<IdempotencyRecord>(e =>
        {
            e.Property(r => r.Scope).HasMaxLength(64).IsRequired();
            e.HasIndex(r => new { r.TenantId, r.Scope, r.Key }).IsUnique();
        });
        modelBuilder.Entity<ProductionOrderLine>(e =>
        {
            e.Property(l => l.Kind).HasMaxLength(16).IsRequired();
            e.Property(l => l.Name).HasMaxLength(300);
            e.Property(l => l.Sku).HasMaxLength(100);
            e.Property(l => l.Unit).HasMaxLength(20);
            e.Property(l => l.AccountCode).HasMaxLength(32);
            e.Property(l => l.StandardQuantity).HasPrecision(18, 4);
            e.HasOne(l => l.Order).WithMany(o => o.Lines).HasForeignKey(l => l.ProductionOrderId).OnDelete(DeleteBehavior.Cascade);
        });
        // الفواتير القائمة «أساسي»: كل سطر بتصنيفه كما رُحِّل
        foreach (var t in new[] { typeof(Invoice), typeof(SalesInvoice), typeof(PurchaseInvoice), typeof(SalesReturn), typeof(PurchaseReturn) })
        {
            modelBuilder.Entity(t).Property(nameof(InvoiceBase.VatTreatment)).HasDefaultValue(InvoiceVatTreatment.Standard);
            // الفواتير القائمة «غير شامل»: أسعارها وخصومها قبل الضريبة كما صدرت
            modelBuilder.Entity(t).Property(nameof(InvoiceBase.PricingMethod)).HasDefaultValue(InvoicePricingMethod.Exclusive);
        }
        // الحسابات القائمة «اختياري» (سلوكها قبل الإعداد)، وتقارير المراكز تقرأ سطور القيود بمركزها
        modelBuilder.Entity<Account>().Property(a => a.CostCenterPolicy).HasDefaultValue(CostCenterPolicy.Optional);
        modelBuilder.Entity<JournalEntryLine>().HasIndex(l => new { l.TenantId, l.CostCenterId });

        // شواصي الدفعة وبطاقات فاتورة الشراء تُقرأ جماعياً بمعرّف الدفعة/الفاتورة
        modelBuilder.Entity<InvoiceVehicleLine>().HasIndex(l => l.BatchId);
        modelBuilder.Entity<Vehicle>().HasIndex(v => new { v.TenantId, v.PurchaseInvoiceId });

        modelBuilder.Entity<NumberSequence>().Property(s => s.Version).IsConcurrencyToken();
        modelBuilder.Entity<ZatcaUnit>().Property(c => c.Version).IsConcurrencyToken();
        modelBuilder.Entity<ZatcaUnit>().Property(c => c.Environment).HasConversion(ZatcaEnvironmentConverter);
        modelBuilder.Entity<Tenant>().OwnsOne(t => t.ZatcaConfig)
            .Property(c => c.Environment).HasConversion(ZatcaEnvironmentConverter);
        modelBuilder.Entity<InventoryCountApproval>().Property(a => a.Version).IsConcurrencyToken();

        // الأبناء المملوكون للتجميع يُحذفون معه، وأي علاقة أخرى تمنع الحذف (Restrict) لتفادي مسارات حذف متعددة.
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            if (fk.IsOwnership) continue;
            var ownsAsChild = fk.PrincipalToDependent is { IsCollection: true };
            fk.DeleteBehavior = ownsAsChild ? DeleteBehavior.Cascade : DeleteBehavior.Restrict;
        }

        modelBuilder.Entity<ZatcaOnboardingSession>()
            .Property(x => x.Environment).HasConversion(ZatcaEnvironmentConverter).HasMaxLength(16);
        modelBuilder.Entity<ZatcaOnboardingSession>()
            .HasIndex(x => new { x.TenantId, x.UserId, x.Environment, x.StartedAt });
        modelBuilder.Entity<ZatcaComplianceTest>(e =>
        {
            e.Property(x => x.DocumentKey).HasMaxLength(64);
            e.Property(x => x.Status).HasMaxLength(32);
            e.HasIndex(x => new { x.TenantId, x.SessionId, x.DocumentKey }).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.SessionId, x.Status });
            e.HasOne<ZatcaOnboardingSession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private void ApplyTenantFilter<T>(ModelBuilder modelBuilder) where T : BaseEntity
        => modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId);

    // ---------- نطاق الوصول ----------
    // المستندات ذات النطاق (IScopedRecord) يُضاف لمرشّح منشأتها نطاق المستخدم، ويبقى معطّلاً (ScopeMode = 0) ما لم يفعّله
    // مرشّح ScopedRecord في طلبات القراءة؛ فالترحيل والأرصدة والتقارير الداخلية لا تتأثر به.

    /// <summary>نطاق الطلب الحالي (null = كل السجلات).</summary>
    public DataScopeFilter? ActiveDataScope { get; private set; }
    public int ScopeMode { get; private set; }
    public Guid ScopeUserId { get; private set; }
    public List<Guid> ScopeWarehouseIds { get; private set; } = new();
    public List<Guid> ScopeUserIds { get; private set; } = new();

    public void ApplyDataScope(DataScopeFilter? scope)
    {
        ActiveDataScope = scope;
        ScopeMode = scope == null ? 0 : (int)scope.Scope;
        ScopeUserId = scope?.UserId ?? Guid.Empty;
        ScopeWarehouseIds = scope?.WarehouseIds.ToList() ?? new List<Guid>();
        ScopeUserIds = scope == null ? new List<Guid>() : scope.DepartmentUserIds.Append(scope.UserId).Distinct().ToList();
    }

    /// <summary>يعطّل النطاق (ونطاق الموقع) مؤقتاً (قراءة سجل لفحص صلاحيته) ويعيده عند التخلّص.</summary>
    public IDisposable SuspendDataScope()
    {
        var saved = ActiveDataScope;
        var site = (WarehouseFilterOn, WarehouseOwnerOnly);
        ApplyDataScope(null);
        WarehouseFilterOn = false; WarehouseOwnerOnly = false;
        return new ScopeRestorer(() => { ApplyDataScope(saved); (WarehouseFilterOn, WarehouseOwnerOnly) = site; });
    }

    // ---------- موقع الجلسة (المعرض/الموقع) ----------
    // يضبطه وسيط الجلسة لكل طلب: المواقع المسموحة للمستخدم والموقع المختار عند الدخول وإعداد عرض المستندات.
    // الكتابة: المستند الجديد بلا موقع يُختم بموقع الجلسة، والموقع غير المسموح يُرفض. القراءة: يفعّله مرشّح ScopedRecord.

    /// <summary>موقع الجلسة المختار (null = كل المواقع المسموحة).</summary>
    public Guid? SessionWarehouseId { get; private set; }
    /// <summary>المواقع المسموحة للمستخدم (null = كل المواقع).</summary>
    public IReadOnlyList<Guid>? SessionAllowedWarehouseIds { get; private set; }
    /// <summary>site | user (إعداد المنشأة).</summary>
    public string SessionDocumentVisibility { get; private set; } = "site";
    /// <summary>صلاحية كاملة (المالك/المدير): «حسب المستخدم» لا يقيّده.</summary>
    public bool SessionFullAccess { get; private set; }

    public bool WarehouseFilterOn { get; private set; }
    public List<Guid> WarehouseFilterIds { get; private set; } = new();
    public bool WarehouseOwnerOnly { get; private set; }
    public Guid WarehouseOwnerId { get; private set; }

    public void SetWarehouseSession(Guid? siteId, IReadOnlyList<Guid>? allowed, string visibility, bool fullAccess, Guid? userId)
    {
        SessionWarehouseId = siteId;
        SessionAllowedWarehouseIds = allowed;
        SessionDocumentVisibility = visibility;
        SessionFullAccess = fullAccess;
        WarehouseOwnerId = userId ?? Guid.Empty;
    }

    /// <summary>
    /// يفعّل نطاق الموقع على قوائم المستندات: المواقع المسموحة دائماً، و«حسب المعرض» يضيّقها لموقع الجلسة،
    /// و«حسب المستخدم» يعرض مستندات المستخدم نفسه فقط. المستند بلا موقع (قديم) يظهر للجميع.
    /// </summary>
    public void ApplyWarehouseScope()
    {
        var byUser = SessionDocumentVisibility == "user";
        IReadOnlyList<Guid>? sites = !byUser && SessionWarehouseId.HasValue ? new[] { SessionWarehouseId.Value } : SessionAllowedWarehouseIds;
        WarehouseFilterOn = sites != null;
        WarehouseFilterIds = sites?.ToList() ?? new List<Guid>();
        WarehouseOwnerOnly = byUser && !SessionFullAccess && WarehouseOwnerId != Guid.Empty;
    }

    /// <summary>الموقع مسموح للمستخدم الحالي (بلا جلسة أو بلا تقييد = مسموح).</summary>
    public bool IsWarehouseAllowed(Guid siteId) => SessionAllowedWarehouseIds == null || SessionAllowedWarehouseIds.Contains(siteId);

    public void EnsureWarehouseAllowed(Guid siteId)
    {
        if (!IsWarehouseAllowed(siteId)) throw new ForbiddenException(Messages.WarehouseNotAllowed);
    }

    private sealed class ScopeRestorer(Action restore) : IDisposable
    {
        public void Dispose() => restore();
    }

    private static string FilterMethodFor(Type type)
    {
        if (!typeof(IScopedRecord).IsAssignableFrom(type)) return nameof(ApplyTenantFilter);
        if (type == typeof(CommercialContract)) return nameof(ApplyContractScopedFilter);
        return type.GetProperty("WarehouseId")?.PropertyType == typeof(Guid?) ? nameof(ApplyBranchScopedFilter) : nameof(ApplyScopedFilter);
    }

    /// <summary>
    /// العقد (مستند بفرع) كمرشّح الفرع، ونطاق «المسندة إليه» يشمل عضوية المشروع (<see cref="ProjectMember"/>):
    /// مشرف المشروع يرى المشاريع التي هو عضو فيها، ومن نطاقه «الكل» أو صلاحيته كاملة لا يتقيّد (ScopeMode = 0).
    /// </summary>
    private void ApplyContractScopedFilter<T>(ModelBuilder modelBuilder) where T : CommercialContract
        => modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId && (ScopeMode == 0
            || (ScopeMode == 1 && (e.WarehouseId == null || ScopeWarehouseIds.Contains(e.WarehouseId.Value)))
            || (ScopeMode == 2 && e.CreatedByUserId != null && ScopeUserIds.Contains(e.CreatedByUserId.Value))
            || (ScopeMode == 3 && e.CreatedByUserId == ScopeUserId)
            || (ScopeMode == 4 && (e.AssignedToUserId == ScopeUserId || e.CreatedByUserId == ScopeUserId
                || Set<ProjectMember>().Any(m => m.ContractId == e.Id && (m.UserId == ScopeUserId
                    || Set<Employee>().Any(emp => emp.Id == m.EmployeeId && emp.UserId == ScopeUserId))))))
            && (!WarehouseFilterOn || e.WarehouseId == null || WarehouseFilterIds.Contains(e.WarehouseId.Value))
            && (!WarehouseOwnerOnly || e.CreatedByUserId == WarehouseOwnerId));

    /// <summary>مستند بلا موقع: نطاق «فروع محددة» لا يقيّده.</summary>
    private void ApplyScopedFilter<T>(ModelBuilder modelBuilder) where T : BaseEntity, IScopedRecord
        => modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId && (ScopeMode == 0 || ScopeMode == 1
            || (ScopeMode == 2 && e.CreatedByUserId != null && ScopeUserIds.Contains(e.CreatedByUserId.Value))
            || (ScopeMode == 3 && e.CreatedByUserId == ScopeUserId)
            || (ScopeMode == 4 && (e.AssignedToUserId == ScopeUserId || e.CreatedByUserId == ScopeUserId)))
            && (!WarehouseOwnerOnly || e.CreatedByUserId == WarehouseOwnerId));

    /// <summary>مستند بموقع (فرع): المستند بلا موقع لا يتبع فرعاً فيظهر لكل الفروع (ولكل المواقع).</summary>
    private void ApplyBranchScopedFilter<T>(ModelBuilder modelBuilder) where T : BaseEntity, IScopedRecord
        => modelBuilder.Entity<T>().HasQueryFilter(e => e.TenantId == CurrentTenantId && (ScopeMode == 0
            || (ScopeMode == 1 && (EF.Property<Guid?>(e, "WarehouseId") == null || ScopeWarehouseIds.Contains(EF.Property<Guid?>(e, "WarehouseId")!.Value)))
            || (ScopeMode == 2 && e.CreatedByUserId != null && ScopeUserIds.Contains(e.CreatedByUserId.Value))
            || (ScopeMode == 3 && e.CreatedByUserId == ScopeUserId)
            || (ScopeMode == 4 && (e.AssignedToUserId == ScopeUserId || e.CreatedByUserId == ScopeUserId)))
            && (!WarehouseFilterOn || EF.Property<Guid?>(e, "WarehouseId") == null || WarehouseFilterIds.Contains(EF.Property<Guid?>(e, "WarehouseId")!.Value))
            && (!WarehouseOwnerOnly || e.CreatedByUserId == WarehouseOwnerId));

    /// <summary>متابعة اعتماد المستندات من شاشاتها (يعيّنه حاوي الخدمات لكل طلب؛ null خارج الطلبات وفي الاختبارات).</summary>
    public ERP.Service.Services.Shared.IDocumentApprovalHook? ApprovalHook { get; set; }

    /// <summary>
    /// يكمّل معرّفات الحسابات (XAccountId) من رموزها على السجلات المتتبَّعة دون حفظ (docs/accountid-migration): يُستدعى قبل بناء قيد
    /// من مستند لم يُحفظ بعد، فيأخذ الترحيل المعرّف من المستند نفسه. التعارض يُرفض كما في الحفظ.
    /// </summary>
    public Task SyncAccountReferencesAsync(CancellationToken ct = default)
    {
        if (PreserveStamps) return Task.CompletedTask;
        StampEntities();
        return AccountReferenceSync.ApplyAsync(this, ct);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        if (ApprovalHook != null && !PreserveStamps) await ApprovalHook.BeforeSaveAsync(this, cancellationToken);
        GuardContractStatus();
        GuardResourceCostHistory();
        StampWarehouses();
        StampEntities();
        if (!PreserveStamps) await AccountReferenceSync.ApplyAsync(this, cancellationToken);
        var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        _resourceCostFromHistory.Clear();
        return saved;
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        if (ApprovalHook != null && !PreserveStamps) ApprovalHook.BeforeSaveAsync(this, CancellationToken.None).GetAwaiter().GetResult();
        GuardContractStatus();
        GuardResourceCostHistory();
        StampWarehouses();
        StampEntities();
        if (!PreserveStamps) AccountReferenceSync.ApplyAsync(this, CancellationToken.None).GetAwaiter().GetResult();
        var saved = base.SaveChanges(acceptAllChangesOnSuccess);
        _resourceCostFromHistory.Clear();
        return saved;
    }

    /// <summary>
    /// موقع المستندات ذات النطاق: الجديد بلا موقع يأخذ موقع الجلسة، ولا يُحفظ مستند (جديد أو نُقل موقعه) في موقع غير مسموح للمستخدم.
    /// </summary>
    private void StampWarehouses()
    {
        if (PreserveStamps) return;
        foreach (var entry in ChangeTracker.Entries<IScopedRecord>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            var site = entry.Metadata.FindProperty("WarehouseId");
            if (site == null) continue;
            var property = entry.Property(site.Name);
            if (entry.State == EntityState.Added && property.CurrentValue == null)
            {
                if (SessionWarehouseId.HasValue) property.CurrentValue = SessionWarehouseId;
                // مستخدم مقيّد بمواقع ولم يختر موقعاً: لا يُنشأ مستند بلا موقع
                else if (SessionAllowedWarehouseIds != null) throw new ValidationFailedException(Messages.WarehouseRequired);
            }
            if (property.CurrentValue is Guid id && (entry.State == EntityState.Added || property.IsModified))
                EnsureWarehouseAllowed(id);
        }
    }

    /// <summary>
    /// حارس حالة العقد تحت كل مسارات الحفظ: العقد الجديد «مسودة» بسطر سجل افتتاحي، وتغيّر حالته لا يُحفظ إلا مع سطر سجل
    /// لانتقال معرّف من الحالة نفسها (ما تكتبه دالة الانتقال وحدها)، وسطور السجل لا تُعدَّل. الملخص القديم Status يُشتق من الحالة.
    /// </summary>
    private void GuardContractStatus()
    {
        if (PreserveStamps) return; // نسخ بيانات المنشأة كما هي
        var logs = ChangeTracker.Entries<ContractStatusLog>().ToList();
        if (logs.Any(l => l.State == EntityState.Modified)) throw new ConflictException(Messages.ContractStatusLogImmutable);
        var added = logs.Where(l => l.State == EntityState.Added).Select(l => l.Entity).ToList();

        foreach (var entry in ChangeTracker.Entries<CommercialContract>())
        {
            var c = entry.Entity;
            if (entry.State == EntityState.Added)
            {
                if (c.Stage != ContractStageDefinition.Draft || !added.Any(l => l.ContractId == c.Id && l.FromStatus == null && l.ToStatus == c.Stage))
                    throw new ConflictException(Messages.ContractStatusOutsideWorkflow);
            }
            else if (entry.State == EntityState.Modified)
            {
                var from = entry.OriginalValues.GetValue<string>(nameof(CommercialContract.Stage));
                if (from != c.Stage && !added.Any(l => l.ContractId == c.Id && l.TransitionId != null && l.FromStatus == from && l.ToStatus == c.Stage))
                    throw new ConflictException(Messages.ContractStatusOutsideWorkflow);
            }
            else continue;
            c.Status = Services.Accounting.CommercialContractService.StatusFor(c.Stage);
        }
    }

    /// <summary>موارد أُعيدت تكلفتها المخزّنة إلى سطر قائم في سجلها في هذا الحفظ (لا تحتاج سطراً جديداً).</summary>
    private readonly HashSet<Guid> _resourceCostFromHistory = new();

    /// <summary>تكلفة المورد المخزّنة أُخذت من سطر قائم في سجله: حارس الحفظ لا يضيف له سطراً.</summary>
    internal void MarkResourceCostFromHistory(Guid resourceId) => _resourceCostFromHistory.Add(resourceId);

    /// <summary>
    /// حارس سجل تكلفة موارد المقاولات تحت كل مسارات الحفظ: السطر لا يُعدَّل، ولا يُحذف إلا مع حذف مورده. والمورد الجديد أو الذي
    /// تغيّرت تكلفته المخزّنة دون سطر سجل في الحفظ نفسه يُضاف له سطر بتكلفته سارياً اليوم (سبب «النظام»)، فلا يفلت تغيير من السجل.
    /// </summary>
    private void GuardResourceCostHistory()
    {
        if (PreserveStamps) return; // نسخ بيانات المنشأة كما هي (السجل يُنسخ معها)
        var costs = ChangeTracker.Entries<ConstructionResourceCost>().ToList();
        if (costs.Any(c => c.State == EntityState.Modified)) throw new ConflictException(Messages.ResourceCostHistoryImmutable);
        var deletedResources = ChangeTracker.Entries<ConstructionResource>().Where(r => r.State == EntityState.Deleted).Select(r => r.Entity.Id).ToHashSet();
        if (costs.Any(c => c.State == EntityState.Deleted && !deletedResources.Contains(c.Entity.ResourceId)))
            throw new ConflictException(Messages.ResourceCostHistoryImmutable);

        var recorded = costs.Where(c => c.State == EntityState.Added).Select(c => c.Entity.ResourceId).ToHashSet();
        var missing = ChangeTracker.Entries<ConstructionResource>()
            .Where(e => !recorded.Contains(e.Entity.Id) && !_resourceCostFromHistory.Contains(e.Entity.Id)
                && (e.State == EntityState.Added
                    || (e.State == EntityState.Modified && e.OriginalValues.GetValue<decimal>(nameof(ConstructionResource.StandardCost)) != e.Entity.StandardCost)))
            .Select(e => e.Entity).ToList();
        if (missing.Count == 0) return;

        var currency = Set<Tenant>().AsNoTracking().Select(t => t.Currency).FirstOrDefault();
        var today = DateTime.UtcNow.Date;
        foreach (var r in missing)
        {
            r.CostEffectiveFrom = today;
            Add(new ConstructionResourceCost
            {
                ResourceId = r.Id, EffectiveFrom = today, UnitCost = r.StandardCost, Currency = string.IsNullOrEmpty(currency) ? "SAR" : currency,
                Source = r.CostSource, Unit = r.Unit, HoursPerUnit = r.HoursPerUnit, Reason = ResourceCostReasons.System,
            });
        }
    }

    private void StampEntities()
    {
        SyncConstrainedColumns();
        if (PreserveStamps) return;
        var tenantId = _tenant.TenantId;
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity is Tenant t)
                    {
                        t.TenantId = t.Id; // المنشأة مرجعها الذاتي
                    }
                    else if (tenantId.HasValue)
                    {
                        if (entry.Entity.TenantId != Guid.Empty && entry.Entity.TenantId != tenantId.Value)
                            throw new InvalidOperationException(Messages.CannotSaveOtherTenantRecord);
                        entry.Entity.TenantId = tenantId.Value;
                    }
                    else if (entry.Entity.TenantId == Guid.Empty)
                    {
                        throw new InvalidOperationException(Messages.CannotSaveRecordWithoutTenant);
                    }
                    entry.Entity.CreatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Property(nameof(BaseEntity.TenantId)).IsModified = false;
                    entry.Property(nameof(BaseEntity.CreatedAt)).IsModified = false;
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }

    /// <summary>الأعمدة المقيّدة بمفاتيح أجنبية تُشتق من الحقول التي يتعامل معها الكود والـ API (PartyId، ItemId).</summary>
    private void SyncConstrainedColumns()
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            if (entry.Entity is IPartyDocument doc) PartySide.Sync(doc);
            if (entry.Entity is InvoiceItemBase item) item.ProductId = item.ItemId == Guid.Empty ? null : item.ItemId;
        }
    }
}
