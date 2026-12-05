using A = ERP.Core.DTOs.Shared.ScreenAction;

namespace ERP.Service.Services.Shared;

/// <summary>مجموعة الإجراء في محرر الصلاحيات.</summary>
public enum PermissionActionGroup { Access, Data, Workflow, Reports }

public sealed record PermissionActionDefinition(A Action, string Code, PermissionActionGroup Group, string NameAr, string NameEn, A Legacy);

public sealed record PermissionModuleDefinition(string Id, string NameAr, string NameEn, string Icon);

/// <summary>
/// شاشة صلاحيات: الإجراءات التي تدعمها فعلاً، ومسارات الواجهة التي تفتحها (لحارس المسارات والقائمة).
/// <paramref name="InheritsFrom"/>: شاشة فُصلت من شاشة أقدم، فإن لم تُحفظ لها صلاحيات بعد ورثت صلاحيات الأصل.
/// <paramref name="Restricted"/>: صلاحية حسّاسة لا تُمنح افتراضياً إلا للأدوار الإدارية.
/// <paramref name="Legacy"/>: مصدر الإجراء في الأعمدة الخمسة القديمة إن خالف الافتراضي في <see cref="PermissionCatalog.Actions"/>.
/// <paramref name="OptIn"/>: لا تُمنح افتراضياً لأي دور (ولا الإدارية)؛ تُمنح بتحديدها صراحةً في شاشة الصلاحيات.
/// </summary>
public sealed record PermissionScreenDefinition(
    string Id, string ModuleId, string NameAr, string NameEn, A[] Actions, string[] Routes,
    bool Restricted = false, string? InheritsFrom = null, IReadOnlyDictionary<A, A>? Legacy = null, bool OptIn = false);

/// <summary>
/// كتالوج الصلاحيات: المصدر الوحيد للوحدات والشاشات والإجراءات. يقرأ منه السرفر (التحقق) والواجهة (المحرر، الحارس، الأزرار)
/// عبر GET /permissions/catalog، فلا تُكرَّر قائمة الشاشات في الواجهة. إضافة إجراء لشاشة = سطر هنا + سمة على الـ endpoint.
/// </summary>
public static class PermissionCatalog
{
    /// <summary>شاشة مركز الاعتماد الموحّد.</summary>
    public const string ApprovalCenterScreenId = "approval-center";
    public const string ProjectsScreenId = "projects";
    public const string ProjectFinancialSettingsScreenId = "project-financial-settings";
    public const string ProjectAdvancesScreenId = "project-advances";
    public const string ProjectCertificatesScreenId = "project-certificates";
    public const string ProjectCertificateApprovalScreenId = "project-certificate-approval";
    public const string ProjectRetentionScreenId = "project-retentions";
    public const string ProjectReportsScreenId = "project-reports";
    public const string ProjectManualDeductionScreenId = "project-manual-deduction";
    public const string ProjectValueOverrideScreenId = "project-value-override";
    public static readonly PermissionActionDefinition[] Actions =
    {
        new(A.View, "view", PermissionActionGroup.Access, "عرض", "View", A.View),
        new(A.Create, "create", PermissionActionGroup.Data, "إضافة", "Create", A.Create),
        new(A.Edit, "edit", PermissionActionGroup.Data, "تعديل", "Edit", A.Edit),
        new(A.Delete, "delete", PermissionActionGroup.Data, "حذف", "Delete", A.Delete),
        new(A.Review, "review", PermissionActionGroup.Workflow, "مراجعة", "Review", A.Approve),
        new(A.Approve, "approve", PermissionActionGroup.Workflow, "اعتماد", "Approve", A.Approve),
        new(A.Reject, "reject", PermissionActionGroup.Workflow, "رفض", "Reject", A.Approve),
        new(A.Cancel, "cancel", PermissionActionGroup.Workflow, "إلغاء", "Cancel", A.Approve),
        new(A.Sign, "sign", PermissionActionGroup.Workflow, "توقيع", "Sign", A.Approve),
        new(A.Close, "close", PermissionActionGroup.Workflow, "إغلاق", "Close", A.Approve),
        new(A.Reopen, "reopen", PermissionActionGroup.Workflow, "إعادة فتح", "Reopen", A.Approve),
        new(A.Post, "post", PermissionActionGroup.Workflow, "ترحيل", "Post", A.Edit),
        new(A.Import, "import", PermissionActionGroup.Workflow, "استيراد", "Import", A.Create),
        new(A.Discount, "discount", PermissionActionGroup.Workflow, "خصم يدوي", "Manual Discount", A.Approve),
        // أدوار دورة العقد: مُعد العقد، المراجع القانوني، المراجع المالي، لجنة الفحص، أمين الموقع (صاحب الصلاحية = اعتماد، المحاسب = ترحيل)
        new(A.Submit, "submit", PermissionActionGroup.Workflow, "إرسال للمراجعة", "Submit for Review", A.Edit),
        new(A.LegalReview, "legal_review", PermissionActionGroup.Workflow, "مراجعة قانونية", "Legal Review", A.Approve),
        new(A.FinancialReview, "financial_review", PermissionActionGroup.Workflow, "مراجعة مالية", "Financial Review", A.Approve),
        new(A.Inspect, "inspect", PermissionActionGroup.Workflow, "فحص واستلام أولي", "Inspection & Acceptance", A.Approve),
        new(A.Receive, "receive", PermissionActionGroup.Workflow, "استلام ومرتجع", "Receive & Return", A.Create),
        // التكاملات الخارجية (واتساب): الربط والفصل إداريان، والإرسال للمستخدم الذي ينشئ المستندات
        new(A.Connect, "connect", PermissionActionGroup.Workflow, "ربط الحساب", "Connect Account", A.Edit),
        new(A.Send, "send", PermissionActionGroup.Workflow, "إرسال", "Send", A.Create),
        new(A.Disconnect, "disconnect", PermissionActionGroup.Workflow, "فصل الحساب", "Disconnect Account", A.Delete),
        // مركز الاعتماد: إدارة الطلبات (رؤية كل المعلّق، والاعتماد عن المستوى الحالي، والإجراء الجماعي)
        new(A.Manage, "manage", PermissionActionGroup.Workflow, "إدارة", "Manage", A.Approve),
        new(A.Print, "print", PermissionActionGroup.Reports, "طباعة", "Print", A.View),
        new(A.Export, "export", PermissionActionGroup.Reports, "تصدير Excel", "Export Excel", A.View),
        new(A.Pdf, "pdf", PermissionActionGroup.Reports, "تصدير PDF", "Export PDF", A.View),
    };

    public static readonly PermissionModuleDefinition[] Modules =
    {
        new("contracts", "العقود", "Contracts", "description"),
        new("sales", "المبيعات", "Sales", "point_of_sale"),
        new("purchases", "المشتريات", "Purchases", "shopping_cart"),
        new("accounting", "المحاسبة", "Accounting", "account_balance"),
        new("inventory", "المخزون", "Inventory", "inventory_2"),
        new("master-data", "البيانات الرئيسية", "Master Data", "folder_shared"),
        new("hr", "الموارد البشرية", "Human Resources", "groups"),
        new("car-showroom", "معارض السيارات", "Car Showroom", "directions_car"),
        new(WorkshopModuleId, "ورش السيارات", "Automotive Workshop", "car_repair"),
        new(EquipmentRentalModuleId, "تأجير المعدات", "Equipment Rental", "front_loader"),
        new(TailoringModuleId, "الخياطة والتفصيل", "Tailoring & Garments", "checkroom"),
        new(ProjectsModuleId, "إدارة المشاريع", "Project Management", "work"),
        new(ManagementModuleId, "الإدارة", "Management", "admin_panel_settings"),
        new("reports", "التقارير", "Reports", "insights"),
        new("settings", "الإعدادات", "Settings", "settings"),
    };

    private static readonly A[] Docs = { A.Print, A.Export, A.Pdf };
    private static A[] Crud(params A[] extra) => new[] { A.View, A.Create, A.Edit, A.Delete }.Concat(extra).Concat(Docs).ToArray();
    private static Dictionary<A, A> CancelFromEdit => new() { [A.Cancel] = A.Edit };

    public static readonly PermissionScreenDefinition[] Screens =
    {
        new(CommercialContractsScreenId, "contracts", "العقود التجارية ومراحلها", "Commercial Contracts & Stages",
            Crud(A.Submit, A.LegalReview, A.FinancialReview, A.Approve, A.Inspect, A.Receive, A.Post), new[] { "contracts", "construction/feasibility" }, InheritsFrom: "sales"),
        // أنواع العقود (المسار والفوترة وحد التبسيط): ترث صلاحية العقود حتى تُحفظ لها صلاحية مستقلة
        new(ContractTypesScreenId, "contracts", "أنواع العقود", "Contract Types",
            new[] { A.View, A.Edit }, new[] { "contract-types" }, InheritsFrom: CommercialContractsScreenId),
        // مكتبة المقاولات (الموارد والبنود القياسية وتصنيفها): ترث صلاحية العقود حتى تُحفظ لها صلاحية مستقلة
        new(ConstructionLibraryScreenId, "contracts", "مكتبة المقاولات (الموارد والبنود)", "Construction Library (Resources & Items)",
            Crud(), new[] { "construction", "construction/library" }, InheritsFrom: CommercialContractsScreenId),
        // مكتبة تكاليف المقاولات (التكلفة المعيارية للموارد وسجلها): التعديل يحرس إدخال التكلفة اليدوية وتفصيلها والأسعار المجدولة؛
        // ترث صلاحية مكتبة المقاولات حتى تُحفظ لها صلاحية مستقلة
        new(ConstructionCostLibraryScreenId, "contracts", "مكتبة تكاليف المقاولات", "Construction Cost Library",
            new[] { A.View, A.Edit }.Concat(Docs).ToArray(), new[] { "construction/cost-library" }, InheritsFrom: ConstructionLibraryScreenId),
        // مشاريع المقاولات (العقد هو المشروع): إعداد المشروع (الملف، ساعات العمل، المراحل، الأعضاء) ولوحاته؛ ترث صلاحية العقود
        new(ConstructionProjectsScreenId, "contracts", "مشاريع المقاولات (الإعداد والمتابعة)", "Construction Projects (Setup & Monitoring)",
            new[] { A.View, A.Edit }.Concat(Docs).ToArray(), new[] { "construction/projects", "construction/performance" }, InheritsFrom: CommercialContractsScreenId),
        // إدارة المشاريع المحاسبية العامة (كيانات مستقلة عن عقود المقاولات).
        new(ProjectsScreenId, ProjectsModuleId, "المشاريع", "Projects", Crud(A.Close, A.Reopen), new[] { "projects" }),
        new(ProjectFinancialSettingsScreenId, ProjectsModuleId, "إعدادات المشاريع المالية", "Project Financial Settings",
            new[] { A.View, A.Edit }, new[] { "projects" }),
        new(ProjectAdvancesScreenId, ProjectsModuleId, "الدفعات المقدمة للمشاريع", "Project Advances",
            Crud(A.Post, A.Cancel), new[] { "projects" }),
        new(ProjectCertificatesScreenId, ProjectsModuleId, "مستخلصات المشاريع", "Project Progress Certificates",
            Crud(A.Submit, A.Cancel, A.Post), new[] { "projects" }),
        new(ProjectCertificateApprovalScreenId, ProjectsModuleId, "مراجعة واعتماد مستخلصات المشاريع", "Project Certificate Review & Approval",
            new[] { A.View, A.Review, A.Approve, A.Reject }, new[] { "projects" }),
        new(ProjectRetentionScreenId, ProjectsModuleId, "ضمانات المشاريع", "Project Retentions",
            new[] { A.View, A.Post }, new[] { "projects" }),
        new(ProjectReportsScreenId, ProjectsModuleId, "تقارير المشاريع", "Project Reports",
            new[] { A.View, A.Print, A.Export, A.Pdf }, new[] { "projects" }),
        new(ProjectManualDeductionScreenId, ProjectsModuleId, "الاستقطاع اليدوي لمستخلص مشروع", "Project Manual Certificate Deduction",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true, OptIn: true),
        new(ProjectValueOverrideScreenId, ProjectsModuleId, "تجاوز مطابقة قيمة المشروع", "Project Contract Value Override",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true, OptIn: true),
        // التقرير اليومي للموقع: المشرف يسجّل ويقدّم، والمهندس المسؤول يعتمد أو يعيد (الاعتماد)؛ يرث صلاحية العقود حتى تُحفظ له صلاحية
        // صرف مواد الموقع للمشاريع: أمين الموقع يُنشئ ويرحّل، والإلغاء يعكس الأثر؛ يرث صلاحية مشاريع المقاولات حتى تُحفظ له صلاحية
        new(ProjectMaterialIssuesScreenId, "contracts", "صرف مواد الموقع للمشاريع", "Project Material Issues",
            Crud(A.Post, A.Cancel), Array.Empty<string>(), InheritsFrom: ConstructionProjectsScreenId),
        // حجز مخزون الموقع للمشاريع: الإضافة حجز، والتعديل تحرير وطلب تحويل لمشروع آخر، والاعتماد لتحويل التخصيص (لا يعتمده مقدّمه)
        new(ProjectStockReservationsScreenId, "contracts", "حجز مخزون المشاريع وتحويل التخصيص", "Project Stock Reservations",
            new[] { A.View, A.Create, A.Edit, A.Approve }, Array.Empty<string>(), InheritsFrom: ProjectMaterialIssuesScreenId),
        // طلب شراء (أو تعديله أو اعتماده) لمرحلة تنفيذ لم تبدأ بعد: تفويض حسّاس لا يُمنح افتراضياً إلا للأدوار الإدارية
        new(ProjectFuturePhasePurchaseScreenId, "contracts", "مشاريع المقاولات: الشراء لمرحلة مستقبلية", "Construction Projects: Purchase for a Future Phase",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true),
        new(SiteDailyReportsScreenId, "contracts", "التقرير اليومي للموقع (الإنجاز بالساعة)", "Site Daily Reports (Hourly Progress)",
            Crud(A.Submit, A.Approve), new[] { "construction/site-reports" }, InheritsFrom: CommercialContractsScreenId),
        // حضور فريق المشروع بالموقع: العرض لمتابعة الفريق، والاعتماد لمراجعة استثناءات خارج النطاق. بيانات موقع شخصية: لا ترث
        // صلاحية أخرى، فلا يطّلع عليها إلا من مُنحها صراحة (قوالب مدير المشروع والمهندس المشرف ومشرف الموقع تمنحها)
        new(ProjectAttendanceScreenId, "contracts", "حضور فريق المشروع بالموقع واستثناءاته", "Project Team GPS Attendance & Exceptions",
            new[] { A.View, A.Approve }, Array.Empty<string>()),
        // اعتماد المستخلص (أو إعادته للتعديل) منفصلاً عن اعتماد العقد نفسه: مهندس/مدير يعتمد المستخلصات دون أن يعتمد العقود؛
        // يرث «اعتماد» العقود التجارية حتى تُحفظ له صلاحية مستقلة (فلا يتغير شيء لمن يعتمد اليوم)
        // المعدات والآليات: السجل والإسناد والتشغيل وعقود الإيجار واللوحة والتقارير؛ ترث صلاحية مشاريع المقاولات حتى تُحفظ لها صلاحية.
        // «إغلاق» = إغلاق عقد الإيجار، و«ترحيل» = تسجيل وقود أو مصروف بقيد
        new(EquipmentScreenId, "contracts", "المعدات والآليات (السجل والإسناد والتشغيل والإيجار)", "Equipment & Machinery (Registry, Assignment, Operation, Rental)",
            Crud(A.Approve, A.Close, A.Post), new[] { "construction/equipment", "rental/equipment" }, InheritsFrom: ConstructionProjectsScreenId),
        // صيانة المعدات (أوامر العمل وقطع الغيار): الإكمال يصرف القطع ويقيّد التكلفة (ترحيل)، والإلغاء يعكسها؛ ترث صلاحية المعدات
        new(EquipmentMaintenanceScreenId, "contracts", "صيانة المعدات (أوامر العمل وقطع الغيار)", "Equipment Maintenance (Work Orders & Spare Parts)",
            Crud(A.Post, A.Cancel), Array.Empty<string>(), InheritsFrom: EquipmentScreenId),
        new(ContractCertificateApprovalScreenId, "contracts", "المستخلصات: اعتماد المستخلص أو إعادته", "Progress Certificates: Approve or Return",
            new[] { A.Approve }, Array.Empty<string>(), InheritsFrom: CommercialContractsScreenId),

        new("sales", "sales", "فواتير المبيعات ونقاط البيع (POS)", "Sales Invoices & POS",
            Crud(A.Approve, A.Post, A.Cancel, A.Discount),
            new[] { "sales", "pos", "agreements", "sales/agreements", "purchases/agreements", "orders", "delivery-notes", "sales/delivery-notes", "contracts/delivery-notes" },
            Legacy: CancelFromEdit),
        // بيان التسليم من فاتورة بيع «غير مسلّمة» (سياسة إدارة التسليم): إنشاؤه منفصل عن الفواتير، يرث «المبيعات» حتى تُحفظ له صلاحية.
        // اعتماد التسليم في «متابعة التوصيل» (استلام)، واستلام المشتريات في «متابعة التوريد والاستلام» (مستقلة أصلاً)
        new(SalesInvoiceDeliveryNotesScreenId, "sales", "بيانات التسليم من فواتير المبيعات", "Delivery Notes from Sales Invoices",
            new[] { A.View, A.Create, A.Edit, A.Delete }, Array.Empty<string>(), InheritsFrom: "sales"),
        // متابعة التوصيل وتقاريرها: صلاحيات مستقلة لكل إجراء (لا ترث المبيعات)
        new(DeliveryTrackingScreenId, "sales", "متابعة التوصيل", "Delivery Tracking",
            new[] { A.View, A.Review, A.Send, A.Receive, A.Cancel, A.Print, A.Export }, new[] { "delivery-tracking", "sales/delivery-tracking" }),
        new(DeliveryReportsScreenId, "sales", "تقارير التوصيل", "Delivery Reports",
            new[] { A.View, A.Print, A.Export, A.Pdf }, new[] { "delivery-reports", "sales/delivery-reports" }),
        new("sales-returns", "sales", "مرتجع المبيعات والإشعارات الدائنة", "Sales Returns & Credit Notes",
            Crud(A.Approve, A.Post), new[] { "sales/returns" }),
        new(PermissionService.InvoiceTaxTreatmentOverrideScreenId, "sales", "الفواتير: تجاوز التصنيف الضريبي للصنف في سطر الفاتورة", "Invoices: Override Item Tax Treatment on a Line",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true),
        // طريقة تسعير فواتير المبيعات والمشتريات: من يملك الاثنتين يبدّل بينهما، ومن يملك واحدة تُفرض عليه
        new(PermissionService.InvoiceVatExclusivePricingScreenId, "sales", "الفواتير: التسعير غير الشامل للضريبة", "Invoices: VAT-Exclusive Pricing",
            new[] { A.Edit }, Array.Empty<string>()),
        // الشامل: غير ممنوح افتراضياً لأي دور، وفي المبيعات يحتاج أيضاً تفعيله للمنشأة (AccountingSettings.AllowSalesVatInclusivePricing)
        new(PermissionService.InvoiceVatInclusivePricingScreenId, "sales", "الفواتير: التسعير الشامل للضريبة", "Invoices: VAT-Inclusive Pricing",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true, OptIn: true),

        new("purchases", "purchases", "فواتير المشتريات وتكلفة المخزون", "Purchase Invoices",
            Crud(A.Approve, A.Post), new[] { "purchases", "stock-transfers", "costing", "purchases/delivery-notes" }),
        new(PurchaseLandedCostsScreenId, "purchases", "التكاليف الإضافية للمشتريات (شحن، جمارك، تخليص)", "Purchase Landed Costs (Freight, Customs, Clearance)",
            Crud(A.Approve, A.Cancel), new[] { "purchases/landed-costs" }, InheritsFrom: "purchases"),
        new(PurchaseInvoiceCorrectionsScreenId, "purchases", "تصحيح فواتير المشتريات المرحّلة (فرق السعر، المراكز، زيادة الكمية)", "Posted Purchase Invoice Corrections",
            Crud(A.Post, A.Cancel), new[] { "purchases/invoice-corrections" }, InheritsFrom: "purchases"),
        // اعتماد طلب الشراء منفصلاً عن اعتماد فواتير المشتريات: مدير يعتمد الطلبات (بحد اعتماده) دون صلاحية على الفواتير؛
        // يرث «اعتماد» المشتريات حتى تُحفظ له صلاحية مستقلة
        new(PurchaseRequisitionApprovalScreenId, "purchases", "طلبات الشراء: اعتماد الطلب", "Purchase Requisitions: Approve",
            new[] { A.Approve }, Array.Empty<string>(), InheritsFrom: "purchases"),
        // ترسية عروض الموردين (اعتماد العرض) وإلغاء طلب العروض منفصلة عن إدخال العروض؛ ترث «اعتماد» المشتريات حتى تُحفظ
        new(PurchaseQuotationAwardScreenId, "purchases", "دورة الشراء: ترسية عروض الموردين", "Purchase Cycle: Award Supplier Quotations",
            new[] { A.Approve }, Array.Empty<string>(), InheritsFrom: "purchases"),
        // متابعة توريد المشتريات وتقاريرها: تُمنح يدوياً فقط (OptIn)، لا ترث المشتريات ولا تُمنح لأدوار عرضها تلقائياً
        new(PurchaseReceiptTrackingScreenId, "purchases", "متابعة التوريد والاستلام", "Purchase Receipt Tracking",
            new[] { A.View, A.Create, A.Edit, A.Reject, A.Cancel, A.Print, A.Export }, new[] { "purchases/receipt-tracking" }, OptIn: true),
        new(PurchaseReceiptReportsScreenId, "purchases", "تقارير التوريد والاستلام", "Purchase Receipt Reports",
            new[] { A.View, A.Print, A.Export, A.Pdf }, new[] { "purchases/receipt-reports" }, OptIn: true),

        new("accounts", "accounting", "دليل الحسابات والقيود اليومية", "Chart of Accounts",
            Crud(A.Approve, A.Post, A.Cancel, A.Close), new[] { "accounts-tree", "cost-centers", "bank-reconciliation", "fiscal-periods", "fixed-assets" }),
        // نقل حساب إلى أب آخر وإعادة ترقيمه: منفصل عن «تعديل» الحسابات حتى لا ينقل المستخدم حساباً عن غير قصد؛
        // حسّاس لا يُمنح افتراضياً إلا للأدوار الإدارية، ويُمنح لغيرها صراحةً من شاشة الصلاحيات
        new(PermissionService.AccountMoveScreenId, "accounting", "دليل الحسابات: نقل حساب إلى أب آخر", "Chart of Accounts: Move Account to Another Parent",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true),
        // بُعد محاسبي على القيود: يرث صلاحية دليل الحسابات (حيث تُدار المراكز) حتى تُحفظ له صلاحية مستقلة
        new(PermissionService.InvoiceCostCenterScreenId, "accounting", "الفواتير: تعيين وتعديل مركز التكلفة", "Invoices: Assign & Change Cost Center",
            new[] { A.Edit }, Array.Empty<string>(), InheritsFrom: "accounts"),
        new("accounting-settings", "accounting", "إعدادات الحسابات المحاسبية وطريقة الجرد", "Accounting Settings & Inventory Method",
            new[] { A.View, A.Edit }, new[] { "accounting-settings", "invoice-settings" }, InheritsFrom: "accounts"),
        // ترقيم المستندات: يرث إعدادات الحسابات (من يملكها يملك هذه) حتى تُحفظ له صلاحية مستقلة
        new("document-numbering", "accounting", "ترقيم المستندات", "Document Numbering",
            new[] { A.View, A.Edit }, new[] { "document-numbering" }, InheritsFrom: "accounting-settings"),
        new("vouchers", "accounting", "سندات القبض والصرف", "Receipt & Payment Vouchers",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "vouchers" }),
        // كل نوع سند بشاشته وصلاحيته المستقلة (الواجهة: /vouchers/receipts ...)، ترث «سندات القبض والصرف» حتى تُحفظ لها صلاحية
        new("receipt-vouchers", "accounting", "سند القبض", "Receipt Voucher",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "vouchers/receipts" }, InheritsFrom: "vouchers"),
        new("compound-receipt-vouchers", "accounting", "سند القبض المركّب", "Compound Receipt Voucher",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "vouchers/compound-receipts" }, InheritsFrom: "vouchers"),
        new("payment-vouchers", "accounting", "سند الصرف", "Payment Voucher",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "vouchers/payments" }, InheritsFrom: "vouchers"),
        new("compound-payment-vouchers", "accounting", "سند الصرف المركّب", "Compound Payment Voucher",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "vouchers/compound-payments" }, InheritsFrom: "vouchers"),
        // قيد اليومية بشاشته المستقلة (/journal-entries)؛ يرث دليل الحسابات (مكان دفتر القيود) حتى تُحفظ له صلاحية
        new("journal-entries", "accounting", "قيد اليومية", "Journal Entry",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "journal-entries" }, InheritsFrom: "accounts"),

        new("warehouses", "inventory", "المواقع", "Warehouses", Crud(), new[] { "master-data/warehouses" }),
        // الفروع فُصلت من المواقع: ترث صلاحيات المواقع حتى تُحفظ لها صلاحيات مستقلة
        new("branches", "inventory", "الفروع", "Branches", Crud(), new[] { "master-data/branches" }, InheritsFrom: "warehouses"),
        new(ProductionOrdersScreenId, "inventory", "مستندات التصنيع (تحويل المواد إلى منتج)", "Production Orders",
            Crud(A.Post, A.Cancel), new[] { "production-orders" }, InheritsFrom: "inventory-counts"),
        // فواتير الصرف والاستلام المخزني: شاشتان مستقلتان (ترحيلهما يحرك المخزون والقيد)، ترثان الجرد حتى تُحفظ لهما صلاحيات
        new("inventory-issues", "inventory", "فواتير الصرف المخزني", "Inventory Issue Invoices",
            Crud(A.Post, A.Cancel), new[] { "inventory-issues" }, InheritsFrom: "inventory-counts"),
        new("inventory-receipts", "inventory", "فواتير الاستلام المخزني", "Inventory Receipt Invoices",
            Crud(A.Post, A.Cancel), new[] { "inventory-receipts" }, InheritsFrom: "inventory-counts"),
        new("inventory-counts", "inventory", "جرد المخزون والمركبات واعتماده", "Inventory Counts & Approvals",
            Crud(A.Approve, A.Reject, A.Cancel), new[] { "inventory-counts", "showroom/inventory-counts" }, Legacy: CancelFromEdit),

        new("master-data", "master-data", "البيانات الرئيسية (العملاء/الموردين/الأصناف)", "Master Data & Entities",
            Crud(A.Import), new[] { "master-data" }),
        new(PermissionService.ItemStandardCostScreenId, "master-data", "الأصناف: تعديل سعر التكلفة لصنف مستخدم (إعادة تقييم)", "Items: Change Cost Price of a Used Item (Revaluation)",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true),
        new(PermissionService.ItemBatchCorrectionScreenId, "master-data", "الأصناف: تصحيح تاريخي تشغيلة لها حركات", "Items: Correct Dates of a Batch with Movements",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true),

        new("hr", "hr", "الموارد البشرية والرواتب", "Human Resources & Payroll",
            Crud(A.Approve, A.Reject, A.Cancel, A.Post, A.Import), new[] { "hr", "payroll" }, Legacy: CancelFromEdit),

        new("car-showroom", "car-showroom", "إدارة وتعاريف معارض السيارات والمبايعات", "Car Showroom & Automotive",
            Crud(A.Approve, A.Reject, A.Cancel, A.Import),
            new[] { "showroom", "car-showroom", "car-procurement", "car-contracts", "master-data/car-agents", "master-data/car-colors" },
            Legacy: CancelFromEdit),
        new(PermissionService.CarCostViewScreenId, "car-showroom", "السيارات: رؤية التكلفة والربح", "Cars: View Cost & Profit",
            new[] { A.View }, Array.Empty<string>(), Restricted: true),
        new(PermissionService.ChargeTreatmentOverrideScreenId, "car-showroom", "السيارات: تعديل معالجة سطر المصروف", "Cars: Override Charge Treatment",
            new[] { A.Edit }, Array.Empty<string>(), Restricted: true),
        new(PermissionService.LandedCostApprovalScreenId, "car-showroom", "السيارات: اعتماد سند التكاليف الإضافية", "Cars: Approve Landed Cost Vouchers",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true),
        new(PermissionService.SoldVehicleAdjustmentScreenId, "car-showroom", "السيارات: قيود التعديل على سيارات مباعة", "Cars: Cost Adjustments on Sold Vehicles",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true),

        // ورش السيارات (إضافة workshop). أمر العمل هو المستند الرئيسي: الشاشات الفرعية ترثه حتى تُحفظ لها صلاحية مستقلة.
        new(WorkshopSettingsScreenId, WorkshopModuleId, "الورش: الإعدادات والخدمات ومراحل العمل وقوالب الفحص", "Workshop: Settings, Services, Stages & Inspection Templates",
            new[] { A.View, A.Edit }, new[] { "workshop/settings" }),
        new(WorkshopVehiclesScreenId, WorkshopModuleId, "الورش: سجل مركبات العملاء وتاريخ صيانتها", "Workshop: Customer Vehicles & Service History",
            Crud(A.Import), new[] { "workshop/vehicles" }),
        // الاستقبال وأمر العمل والتقديرات وموافقة العميل والفوترة والتسليم. «خصم يدوي» = خصم على التقدير أو الفاتورة
        new(WorkshopOrdersScreenId, WorkshopModuleId, "الورش: الاستقبال وأوامر العمل والتقديرات والفوترة والتسليم", "Workshop: Reception, Work Orders, Estimates, Billing & Delivery",
            Crud(A.Approve, A.Close, A.Cancel, A.Reopen, A.Discount), new[] { "workshop", "workshop/reception", "workshop/orders", "workshop/board", "workshop/team" }),
        new(WorkshopTimeLogsScreenId, WorkshopModuleId, "الورش: ساعات الفنيين والتوقف", "Workshop: Technician Time & Downtime",
            new[] { A.View, A.Create, A.Edit, A.Delete }.Concat(Docs).ToArray(), new[] { "workshop/technicians" }, InheritsFrom: WorkshopOrdersScreenId),
        // حجز قطع الغيار وصرفها وإرجاعها لأمر العمل: الترحيل = الصرف بحركة مخزون وقيد، والإلغاء = الإرجاع
        new(WorkshopPartsScreenId, WorkshopModuleId, "الورش: حجز قطع الغيار وصرفها وإرجاعها", "Workshop: Reserve, Issue & Return Spare Parts",
            Crud(A.Post, A.Cancel), Array.Empty<string>(), InheritsFrom: WorkshopOrdersScreenId),
        new(WorkshopQualityScreenId, WorkshopModuleId, "الورش: فحص الجودة قبل التسليم", "Workshop: Quality Check Before Delivery",
            new[] { A.View, A.Approve, A.Reject }, Array.Empty<string>(), InheritsFrom: WorkshopOrdersScreenId),
        // تنفيذ بند لم يوافق عليه العميل باستثناء موثق (سبب ومرفق): تفويض حسّاس
        new(WorkshopUnapprovedExecutionScreenId, WorkshopModuleId, "الورش: تنفيذ بند غير معتمد من العميل (استثناء)", "Workshop: Execute a Line Not Approved by the Customer (Exception)",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true),
        new(WorkshopCostViewScreenId, WorkshopModuleId, "الورش: رؤية التكلفة والربحية", "Workshop: View Cost & Profitability",
            new[] { A.View }.Concat(Docs).ToArray(), new[] { "workshop/reports" }, Restricted: true),
        // التخطيط والجدولة: المنصات والمواعيد وإسناد الأوامر لمنصة وفني ونافذة («إلغاء» = إلغاء موعد)
        new(WorkshopPlanningScreenId, WorkshopModuleId, "الورش: التخطيط والجدولة والمواعيد والمنصات", "Workshop: Planning, Scheduling, Appointments & Bays",
            Crud(A.Cancel), new[] { "workshop/schedule", "workshop/appointments" }, InheritsFrom: WorkshopOrdersScreenId),
        // متابعة ما بعد التسليم وتذكيرات الصيانة: «إغلاق» = إنجاز المتابعة، «إلغاء» = إلغاؤها بسبب
        new(WorkshopFollowUpsScreenId, WorkshopModuleId, "الورش: المتابعة بعد التسليم وتذكيرات الصيانة", "Workshop: Post-Delivery Follow-up & Service Reminders",
            new[] { A.View, A.Create, A.Close, A.Cancel }, new[] { "workshop/follow-ups" }, InheritsFrom: WorkshopOrdersScreenId),
        // تجربة الفني (الجوال): أوامره المسندة وسجل عمله هو فقط («إنشاء» = بدء، «تعديل» = إيقاف وإنهاء سطر)
        new(WorkshopMyJobsScreenId, WorkshopModuleId, "الورش: مهامي (الفني)", "Workshop: My Jobs (Technician)",
            new[] { A.View, A.Create, A.Edit }, new[] { "workshop/my-jobs" }, InheritsFrom: WorkshopTimeLogsScreenId),

        // الخياطة والتفصيل (إضافة tailoring). أمر التفصيل هو المستند الرئيسي: الإنتاج والبروفات والمواد والتسليم والجودة ترثه.
        new(TailoringSettingsScreenId, TailoringModuleId, "الخياطة: الإعدادات وأنواع الملابس والقياسات والتصاميم ومراحل الإنتاج", "Tailoring: Settings, Garment Types, Measurements, Designs & Stages",
            new[] { A.View, A.Edit }, new[] { "tailoring/settings" }),
        new(TailoringCustomersScreenId, TailoringModuleId, "الخياطة: ملفات العملاء وقياساتهم ونسخها", "Tailoring: Customer Profiles & Measurements",
            Crud(), new[] { "tailoring/customers", "tailoring/measurements" }),
        // «اعتماد» = تأكيد الأمر وإصدار فاتورة الدفعة المقدمة، و«خصم يدوي» = سعر مخالف أو خصم على الأمر
        new(TailoringOrdersScreenId, TailoringModuleId, "الخياطة: أوامر التفصيل وعروض الأسعار والدفعات المقدمة", "Tailoring: Orders, Quotations & Advance Payments",
            Crud(A.Approve, A.Close, A.Cancel, A.Reopen, A.Discount), new[] { "tailoring", "tailoring/dashboard", "tailoring/orders", "tailoring/invoices" }),
        new(TailoringProductionScreenId, TailoringModuleId, "الخياطة: لوحة الإنتاج وإسناد القطع ونقل المراحل", "Tailoring: Production Board, Assignment & Stage Moves",
            new[] { A.View, A.Create, A.Edit }.Concat(Docs).ToArray(), new[] { "tailoring/production" }, InheritsFrom: TailoringOrdersScreenId),
        new(TailoringFittingsScreenId, TailoringModuleId, "الخياطة: البروفات وطلبات التعديل", "Tailoring: Fittings & Modification Requests",
            Crud(A.Cancel), new[] { "tailoring/fittings" }, InheritsFrom: TailoringOrdersScreenId),
        // الترحيل = صرف المواد بحركة مخزون وقيد، والإلغاء = الإرجاع
        new(TailoringMaterialsScreenId, TailoringModuleId, "الخياطة: صرف الأقمشة والمواد وإرجاعها", "Tailoring: Fabric & Material Issues and Returns",
            Crud(A.Post, A.Cancel), new[] { "tailoring/materials" }, InheritsFrom: TailoringOrdersScreenId),
        new(TailoringWorkersScreenId, TailoringModuleId, "الخياطة: الخياطون وتخصصاتهم وأجور القطعة", "Tailoring: Tailors, Specialties & Piece Rates",
            new[] { A.View, A.Create, A.Edit }.Concat(Docs).ToArray(), new[] { "tailoring/workers" }),
        new(TailoringDeliveryScreenId, TailoringModuleId, "الخياطة: التسليم وفاتورته", "Tailoring: Delivery & Invoicing",
            new[] { A.View, A.Create, A.Cancel }.Concat(Docs).ToArray(), new[] { "tailoring/delivery" }, InheritsFrom: TailoringOrdersScreenId),
        new(TailoringQualityScreenId, TailoringModuleId, "الخياطة: فحص الجودة قبل التسليم", "Tailoring: Quality Inspection Before Delivery",
            new[] { A.View, A.Approve, A.Reject }, Array.Empty<string>(), InheritsFrom: TailoringOrdersScreenId),
        new(TailoringReportsScreenId, TailoringModuleId, "الخياطة: التقارير التشغيلية", "Tailoring: Operational Reports",
            new[] { A.View }.Concat(Docs).ToArray(), new[] { "tailoring/reports" }),
        new(TailoringCostViewScreenId, TailoringModuleId, "الخياطة: رؤية التكلفة والربحية", "Tailoring: View Cost & Profitability",
            new[] { A.View }.Concat(Docs).ToArray(), Array.Empty<string>(), Restricted: true),

        // تأجير المعدات (إضافة equipment_rental). سجل المعدات نفسه شاشة «equipment» القائمة؛ هنا دورة التأجير للعملاء.
        new(RentalSettingsScreenId, EquipmentRentalModuleId, "التأجير: الإعدادات والفئات والتسعير وأنواع الرسوم", "Rental: Settings, Categories, Pricing & Charge Types",
            new[] { A.View, A.Edit }, new[] { "rental/settings" }),
        new(RentalBookingsScreenId, EquipmentRentalModuleId, "التأجير: التوفر والحجوزات وعروض الأسعار", "Rental: Availability, Bookings & Quotes",
            Crud(A.Approve, A.Cancel), new[] { "rental", "rental/availability", "rental/bookings" }),
        // العقد وتمديده وتجديده: «إغلاق» = إغلاق العقد بعد الاستلام والتسوية، و«إعادة فتح» = فتح عقد مغلق بسبب
        new(RentalContractsScreenId, EquipmentRentalModuleId, "التأجير: عقود التأجير وتمديدها وتجديدها", "Rental: Rental Contracts, Extensions & Renewals",
            Crud(A.Submit, A.Approve, A.Close, A.Reopen, A.Cancel, A.Discount), new[] { "rental/contracts", "rental/dashboard" }),
        // محاضر التسليم والاستلام والنقل: «ترحيل» = اعتماد المحضر فيتغير حال المعدة
        new(RentalHandoversScreenId, EquipmentRentalModuleId, "التأجير: محاضر التسليم والاستلام والنقل", "Rental: Handover, Return & Transport Records",
            Crud(A.Post, A.Cancel), new[] { "rental/handovers" }, InheritsFrom: RentalContractsScreenId),
        // كشوف الساعات (T1): «تقديم» للعميل، و«اعتماد» = تسجيل اعتماد ممثل العميل (أو رفضه)، و«إعادة فتح» = إرجاع المعتمد غير المفوتر للتعديل
        new(RentalTimesheetsScreenId, EquipmentRentalModuleId, "التأجير: كشوف ساعات المعدات واعتماد العميل", "Rental: Equipment Timesheets & Client Approval",
            Crud(A.Submit, A.Approve, A.Reopen), new[] { "rental/timesheets" }, InheritsFrom: RentalContractsScreenId),
        // الرسوم والفوترة الدورية: «ترحيل» = إصدار فاتورة الفترة عبر محرك الفواتير
        new(RentalBillingScreenId, EquipmentRentalModuleId, "التأجير: الرسوم والفوترة الدورية", "Rental: Charges & Periodic Billing",
            Crud(A.Approve, A.Post, A.Cancel), new[] { "rental/billing" }, InheritsFrom: RentalContractsScreenId),
        // التأمينات النقدية: الاستلام والخصم والرد بسندات القبض والصرف القائمة
        new(RentalDepositsScreenId, EquipmentRentalModuleId, "التأجير: التأمينات النقدية والضمانات", "Rental: Security Deposits & Guarantees",
            Crud(A.Post, A.Cancel), new[] { "rental/deposits" }),
        // الإعفاء من رسم (تأخير، تلف، غرامة) أو تخفيضه بسبب: تفويض حسّاس
        new(RentalChargeWaiverScreenId, EquipmentRentalModuleId, "التأجير: الإعفاء من الرسوم والغرامات", "Rental: Waive Charges & Penalties",
            new[] { A.Approve }, Array.Empty<string>(), Restricted: true),

        // الإدارة: سجل التدقيق العام (من فعل ماذا ومتى) — حسّاس، للإداريين افتراضياً
        new(ManagementAuditScreenId, ManagementModuleId, "الإدارة: سجل التدقيق", "Management: Audit Log",
            new[] { A.View }.Concat(Docs).ToArray(), new[] { "management/audit-log" }, Restricted: true),

        new("dashboard", "reports", "لوحة المؤشرات والملخص المالي", "Dashboard & Summary", new[] { A.View }, new[] { "dashboard" }),
        // مركز المراقبة الإدارية: عرض = المؤشرات والسجلات، تعديل = تشغيل الفحص ومعالجة التنبيهات. حسّاس: للأدوار الإدارية افتراضياً
        new("command-center", "reports", "مركز المراقبة الإدارية", "Command Center", new[] { A.View, A.Edit }, new[] { "command-center" }, Restricted: true),
        new("reports", "reports", "التقارير المالية والإقرار الضريبي", "Financial Reports",
            new[] { A.View }.Concat(Docs).ToArray(), new[] { "reports", "financial-statements" }),

        // مركز الاعتماد الموحّد: عرض الطلبات، والقرار، والإدارة (كل المعلّق والاعتماد عن المستوى). حسّاس: للأدوار الإدارية افتراضياً
        new(ApprovalCenterScreenId, "settings", "مركز الاعتماد", "Approval Center", new[] { A.View, A.Approve, A.Manage }, Array.Empty<string>(), Restricted: true),
        new("approval-policies", "settings", "سياسات الموافقات والطلبات", "Approval Policies & Requests",
            new[] { A.View, A.Create, A.Edit, A.Delete, A.Approve, A.Reject }, Array.Empty<string>()),
        new("zatca", "settings", "الربط الإلكتروني والفوترة (ZATCA)", "ZATCA Integration", new[] { A.View, A.Edit }, new[] { "zatca-integration" }),
        // أدوات الصيانة (إعادة احتساب التكاليف...): للإداريين افتراضياً؛ كل أداة تتحقق أيضاً من صلاحية مصدرها في الـ API
        new("maintenance", "settings", "الصيانة وأدوات البيانات", "Maintenance & Data Tools", new[] { A.View, A.Edit }, new[] { "maintenance" }, Restricted: true),
        // تشخيص محلي مؤقت لمسار الربط (لا اتصال بالهيئة ولا كتابة)؛ حسّاس، ونقطته معطّلة افتراضياً بإعداد مستقل
        new("zatca-diagnostics", "settings", "تشخيص ZATCA المحلي (مؤقت)", "ZATCA Local Diagnostics (temporary)", new[] { A.Edit }, Array.Empty<string>(), Restricted: true),
        // تعديل = إدارة (المزامنة والقوالب)
        new(WhatsAppScreenId, "settings", "تكامل واتساب للأعمال", "WhatsApp Business Integration",
            new[] { A.View, A.Connect, A.Edit, A.Disconnect }, new[] { "whatsapp-integration" }, Restricted: true),
        new(WhatsAppSendScreenId, "sales", "إرسال المستندات عبر واتساب", "Send Documents via WhatsApp",
            new[] { A.View, A.Send }, Array.Empty<string>()),
        new("user-permissions", "settings", "إدارة صلاحيات المستخدمين والشاشات", "User Roles & Screen Permissions",
            new[] { A.View, A.Create, A.Edit, A.Delete }, new[] { "users", "permissions", "payment-gateway" }),
    };

    public const string CommercialContractsScreenId = "commercial-contracts";
    public const string ContractTypesScreenId = "contract-types";
    public const string ConstructionLibraryScreenId = "construction-library";
    public const string ConstructionCostLibraryScreenId = "construction-cost-library";
    public const string ConstructionProjectsScreenId = "construction-projects";
    public const string SiteDailyReportsScreenId = "site-daily-reports";
    public const string ProjectAttendanceScreenId = "project-attendance";
    public const string ProjectMaterialIssuesScreenId = "project-material-issues";
    public const string ProjectStockReservationsScreenId = "project-stock-reservations";
    public const string ProjectFuturePhasePurchaseScreenId = "project-future-phase-purchase";
    public const string EquipmentScreenId = "equipment";
    public const string EquipmentMaintenanceScreenId = "equipment-maintenance";
    public const string WhatsAppScreenId = "whatsapp";
    public const string WhatsAppSendScreenId = "whatsapp-send";
    public const string PurchaseLandedCostsScreenId = "purchase-landed-costs";
    public const string PurchaseInvoiceCorrectionsScreenId = "purchase-invoice-corrections";
    public const string PurchaseRequisitionApprovalScreenId = "purchase-requisition-approval";
    public const string PurchaseQuotationAwardScreenId = "purchase-quotation-award";
    public const string ContractCertificateApprovalScreenId = "contract-certificate-approval";
    public const string ProductionOrdersScreenId = "production-orders";

    public const string WorkshopModuleId = "workshop";
    public const string WorkshopSettingsScreenId = "workshop-settings";
    public const string WorkshopVehiclesScreenId = "workshop-vehicles";
    public const string WorkshopOrdersScreenId = "workshop-orders";
    public const string WorkshopTimeLogsScreenId = "workshop-time-logs";
    public const string WorkshopPartsScreenId = "workshop-parts";
    public const string WorkshopQualityScreenId = "workshop-quality";
    public const string WorkshopUnapprovedExecutionScreenId = "workshop-unapproved-execution";
    public const string WorkshopCostViewScreenId = "workshop-cost-view";
    public const string WorkshopPlanningScreenId = "workshop-planning";
    public const string WorkshopFollowUpsScreenId = "workshop-follow-ups";
    public const string WorkshopMyJobsScreenId = "workshop-my-jobs";

    public const string EquipmentRentalModuleId = "equipment-rental";
    public const string ManagementModuleId = "management";
    public const string ManagementAuditScreenId = "management-audit";
    public const string TailoringModuleId = "tailoring";
    /// <summary>مجموعة صلاحيات إدارة المشاريع المحاسبية (وحدة projects).</summary>
    public const string ProjectsModuleId = "projects";
    public const string TailoringSettingsScreenId = "tailoring-settings";
    public const string TailoringCustomersScreenId = "tailoring-customers";
    public const string TailoringOrdersScreenId = "tailoring-orders";
    public const string TailoringProductionScreenId = "tailoring-production";
    public const string TailoringFittingsScreenId = "tailoring-fittings";
    public const string TailoringMaterialsScreenId = "tailoring-materials";
    public const string TailoringWorkersScreenId = "tailoring-workers";
    public const string TailoringDeliveryScreenId = "tailoring-delivery";
    public const string TailoringQualityScreenId = "tailoring-quality";
    public const string TailoringReportsScreenId = "tailoring-reports";
    public const string TailoringCostViewScreenId = "tailoring-cost-view";
    public const string RentalSettingsScreenId = "rental-settings";
    public const string RentalBookingsScreenId = "rental-bookings";
    public const string RentalContractsScreenId = "rental-contracts";
    public const string RentalHandoversScreenId = "rental-handovers";
    /// <summary>متابعة توصيل بيانات التسليم: عرض، خروج للتوصيل (إرسال)، تأكيد الاستلام (استلام)، إلغاء البيان. مستقلة عن المبيعات.</summary>
    public const string DeliveryTrackingScreenId = "delivery-tracking";
    public const string SalesInvoiceDeliveryNotesScreenId = "sales-invoice-delivery-notes";
    /// <summary>تقارير التوصيل (قراءة وطباعة وتصدير).</summary>
    public const string DeliveryReportsScreenId = "delivery-reports";
    /// <summary>متابعة توريد المشتريات: عرض، فتح متابعة/سند من فاتورة مشتريات (إضافة)، الموعد والملاحظات (تعديل)، رفض، إلغاء.</summary>
    public const string PurchaseReceiptTrackingScreenId = "purchase-receipt-tracking";
    /// <summary>تقارير التوريد والاستلام (قراءة وطباعة وتصدير).</summary>
    public const string PurchaseReceiptReportsScreenId = "purchase-receipt-reports";
    public const string RentalBillingScreenId = "rental-billing";
    public const string RentalTimesheetsScreenId = "rental-timesheets";
    public const string RentalDepositsScreenId = "rental-deposits";
    public const string RentalChargeWaiverScreenId = "rental-charge-waiver";

    private static readonly Dictionary<string, PermissionScreenDefinition> ById = Screens.ToDictionary(s => s.Id);
    private static readonly Dictionary<A, PermissionActionDefinition> ActionsByEnum = Actions.ToDictionary(a => a.Action);
    private static readonly Dictionary<string, A> ActionsByCode = Actions.ToDictionary(a => a.Code, a => a.Action, StringComparer.OrdinalIgnoreCase);

    public static PermissionScreenDefinition? Find(string screenId) => ById.GetValueOrDefault(screenId);
    public static string Code(A action) => ActionsByEnum[action].Code;
    public static PermissionActionDefinition Action(A action) => ActionsByEnum[action];
    public static bool TryParse(string? code, out A action)
    {
        action = default;
        return code != null && ActionsByCode.TryGetValue(code.Trim(), out action);
    }

    /// <summary>عمود الأعمدة الخمسة الذي يُشتق منه الإجراء لسجل قديم.</summary>
    public static A LegacySource(string screenId, A action)
        => Find(screenId)?.Legacy?.TryGetValue(action, out var src) == true ? src : ActionsByEnum[action].Legacy;

    /// <summary>عدد كل الصلاحيات (شاشة × إجراء) في الكتالوج.</summary>
    public static int TotalPermissions => Screens.Sum(s => s.Actions.Length);
}
