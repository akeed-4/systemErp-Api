using ERP.Core.Models.Shared;

namespace ERP.Core.Models.Accounting.Projects;

public static class ProjectStatuses
{
    public const string Draft = "draft";
    public const string Active = "active";
    public const string Suspended = "suspended";
    public const string Closed = "closed";
    public const string Cancelled = "cancelled";
    public static readonly string[] All = { Draft, Active, Suspended, Closed, Cancelled };
}

/// <summary>
/// مصدر قيمة العقد: <see cref="Items"/> = إجمالي بنود جدول الكميات النشطة (قبل البنود قيمة مبدئية تُستبدل عند حفظها)،
/// و<see cref="Manual"/> = قيمة يدوية صريحة لا تتبع البنود، وسببها إلزامي ما دامت تختلف عن إجمالي البنود.
/// المستخلصات تُحسب دائماً من البنود؛ قيمة العقد أساس نسبة الإنجاز والدفعة المقدمة والاستقطاع على قيمة العقد.
/// </summary>
public static class ProjectContractValueModes
{
    public const string Items = "items";
    public const string Manual = "manual";
    public static readonly string[] All = { Items, Manual };
}

public static class ProjectMeasurementMethods
{
    public const string Quantity = "quantity";
    public const string Percent = "percent";
    public const string LumpSum = "lump_sum";
    public static readonly string[] All = { Quantity, Percent, LumpSum };
}

public static class ProjectCertificateStatuses
{
    public const string Draft = "draft";
    public const string Submitted = "submitted";
    public const string UnderReview = "under_review";
    public const string Returned = "returned";
    public const string Approved = "approved";
    public const string Invoiced = "invoiced";
    public const string Cancelled = "cancelled";
    public const string Rejected = "rejected";
}

/// <summary>الدفعة المقدمة: مسودة ← مفوترة (فاتورة بيع مرحّلة، ويبدأ استردادها من المستخلصات)، أو ملغاة وهي مسودة.</summary>
public static class ProjectAdvanceStatuses
{
    public const string Draft = "draft";
    public const string Invoiced = "invoiced";
    public const string Cancelled = "cancelled";
}

public static class ProjectDeductionTypes
{
    public const string AdvanceRecovery = "advance_recovery";
    public const string DeferredPayment = "deferred_payment";
    public const string PerformanceRetention = "performance_retention";
    public const string Penalty = "penalty";
    public const string Other = "other";
    public static readonly string[] All = { AdvanceRecovery, DeferredPayment, PerformanceRetention, Penalty, Other };
}

/// <summary>مشروع محاسبي مستقل عن عقود المقاولات. أرقام الطرف ومركز التكلفة مراجع إلى البيانات المشتركة.</summary>
public class Project : BaseEntity, IScopedRecord
{
    public Guid? CreatedByUserId { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string ProjectNumber { get; set; } = string.Empty;
    /// <summary>الاسم العربي (الأساسي والمطلوب).</summary>
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerVatNumber { get; set; }
    public string? ContractNumber { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public Guid? AgreementId { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public decimal ContractValue { get; set; }
    /// <summary>مصدر قيمة العقد (<see cref="ProjectContractValueModes"/>).</summary>
    public string ContractValueMode { get; set; } = ProjectContractValueModes.Items;
    /// <summary>سبب القيمة اليدوية المختلفة عن إجمالي البنود (أمر تغيير، خصم تفاوضي، بنود لم تُفصَّل بعد...).</summary>
    public string? ContractValueOverrideReason { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public Guid? CostCenterId { get; set; }
    public string Status { get; set; } = ProjectStatuses.Draft;
    public string? Notes { get; set; }

    // بيانات الفوترة والطباعة (نموذج فاتورة العميل): بيانات عقد مع العميل لا تحسب شيئاً، تُطبع كما هي
    /// <summary>بنك تحصيل المشروع المطبوع على الفاتورة (من الجهات البنكية للمنشأة).</summary>
    public Guid? BillingBankId { get; set; }
    /// <summary>رقم المنشأة كمورد لدى العميل (Vendor No.).</summary>
    public string? CustomerVendorNumber { get; set; }
    public string? BillingZone { get; set; }
    /// <summary>موقّع الفاتورة (مدير المشروع لدى المنشأة).</summary>
    public string? SignatoryName { get; set; }
    public string? SignatoryTitle { get; set; }
    /// <summary>المُعِد الثاني في ملخص نسب الإنجاز (مهندس الكميات).</summary>
    public string? PreparerName { get; set; }
    public string? PreparerTitle { get; set; }
    /// <summary>أدوار اعتماد العميل على ملخص نسب الإنجاز، مفصولة بفواصل.</summary>
    public string? ClientApprovalRoles { get; set; }

    public Guid Version { get; set; } = Guid.NewGuid();
}

public class ProjectItem : BaseEntity
{
    public Guid ProjectId { get; set; }
    /// <summary>الصنف المخزني أو الخدمي المختار للبند (اختياري؛ البند قد يكون نصاً حراً).</summary>
    public Guid? ProductId { get; set; }
    public int LineNumber { get; set; }
    public string? Code { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string MeasurementMethod { get; set; } = ProjectMeasurementMethods.Quantity;
    public decimal ContractQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal ContractAmount { get; set; }
    public decimal VatRate { get; set; }
    public string VatCategory { get; set; } = "standard";
    public string? VatExemptionReasonCode { get; set; }
    public Guid? RevenueAccountId { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>كل حفظ للإعدادات ينشئ إصداراً جديداً؛ لا تُعدّل النسخ المستخدمة في مستخلصات سابقة.</summary>
public class ProjectFinancialSettings : BaseEntity
{
    public Guid ProjectId { get; set; }
    public int VersionNumber { get; set; }
    public DateTime EffectiveAt { get; set; }
    public string? VatTreatment { get; set; }
    public decimal? DefaultVatRate { get; set; }
    public bool AdvanceEnabled { get; set; }
    public decimal? AdvancePercent { get; set; }
    public decimal? AdvanceFixedAmount { get; set; }
    public decimal? AdvanceRecoveryPercent { get; set; }
    public decimal? AdvanceRecoveryCap { get; set; }
    public string? AdvanceRecoveryMethod { get; set; }
    public Guid? CustomerAccountId { get; set; }
    public Guid? RevenueAccountId { get; set; }
    public Guid? AdvanceAccountId { get; set; }
    public Guid? AdvanceRecoveryAccountId { get; set; }
    public bool RequireCertificateReview { get; set; } = true;
    public bool RequireCertificateApproval { get; set; } = true;
    public bool AllowContractValueOverride { get; set; }
    public virtual ICollection<ProjectDeductionRule> DeductionRules { get; set; } = new List<ProjectDeductionRule>();
}

/// <summary>قواعد مستقلة لكل نوع استقطاع، مرتبطة بإصدار إعدادات واحد.</summary>
public class ProjectDeductionRule : BaseEntity
{
    public Guid SettingsId { get; set; }
    public string Type { get; set; } = ProjectDeductionTypes.Other;
    public bool IsEnabled { get; set; }
    public string CalculationMode { get; set; } = "percent";
    public decimal Rate { get; set; }
    public decimal FixedAmount { get; set; }
    public string CalculationBasis { get; set; } = "current_work";
    public decimal? MaximumAmount { get; set; }
    public decimal? MaximumPercent { get; set; }
    public Guid? AccountId { get; set; }
    public string SettlementMode { get; set; } = "deduct_from_due";
    public string TaxTreatment { get; set; } = "after_tax";
    public bool AllowManualAmount { get; set; }
}

public class ProjectAdvance : BaseEntity
{
    public Guid ProjectId { get; set; }
    public string AdvanceNumber { get; set; } = string.Empty;
    public DateTime AdvanceDate { get; set; }
    public decimal AmountBeforeVat { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public decimal RecoveredAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public string Status { get; set; } = "draft";
    public string? Notes { get; set; }
}

public class ProgressCertificate : BaseEntity
{
    public Guid ProjectId { get; set; }
    public int SequenceNumber { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public DateTime CertificateDate { get; set; }
    public DateTime? PeriodFrom { get; set; }
    public DateTime? PeriodTo { get; set; }
    public string Status { get; set; } = ProjectCertificateStatuses.Draft;
    public int SettingsVersionNumber { get; set; }
    public decimal PreviousWorkValue { get; set; }
    public decimal CurrentWorkValue { get; set; }
    public decimal CumulativeWorkValue { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalWithVat { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPayable { get; set; }
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? Notes { get; set; }
    public string? ReturnNote { get; set; }
    /// <summary>منشئ المستخلص: لا يعتمده هو ولا مُصدِره إلا المالك (فصل المهام).</summary>
    public Guid? CreatedByUserId { get; set; }
    public Guid? SubmittedByUserId { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public virtual ICollection<ProgressCertificateItem> Items { get; set; } = new List<ProgressCertificateItem>();
    public virtual ICollection<ProgressCertificateDeduction> Deductions { get; set; } = new List<ProgressCertificateDeduction>();
}

public class ProgressCertificateItem : BaseEntity
{
    public Guid CertificateId { get; set; }
    public Guid ProjectItemId { get; set; }
    public string? Code { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string MeasurementMethod { get; set; } = ProjectMeasurementMethods.Quantity;
    public decimal ContractQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal PreviousQuantity { get; set; }
    public decimal CurrentQuantity { get; set; }
    public decimal CumulativeQuantity { get; set; }
    public decimal PreviousAmount { get; set; }
    public decimal CurrentAmount { get; set; }
    public decimal CumulativeAmount { get; set; }
    public decimal CompletionPercent { get; set; }
    public decimal VatRate { get; set; }
    public string VatCategory { get; set; } = "standard";
    public decimal VatAmount { get; set; }
}

public class ProgressCertificateDeduction : BaseEntity
{
    public Guid CertificateId { get; set; }
    public Guid? AdvanceId { get; set; }
    public string Type { get; set; } = ProjectDeductionTypes.Other;
    public string Description { get; set; } = string.Empty;
    public string CalculationBasis { get; set; } = string.Empty;
    public decimal BasisAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
    public Guid? AccountId { get; set; }
    public string TaxTreatment { get; set; } = string.Empty;
    public string? ManualReason { get; set; }
    public Guid? EnteredByUserId { get; set; }
}

public class ProjectCertificateTransition : BaseEntity
{
    public Guid CertificateId { get; set; }
    public string FromStatus { get; set; } = string.Empty;
    public string ToStatus { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public DateTime At { get; set; }
    public string? Note { get; set; }
}

/// <summary>Domain link to TPC invoice tables; InvoiceId is validated by invoice services, not a cross-table FK.</summary>
public class ProjectInvoiceLink : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid? CertificateId { get; set; }
    public Guid? AdvanceId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime LinkedAt { get; set; }
}

public class ProjectRetentionSettlement : BaseEntity
{
    public Guid ProjectId { get; set; }
    public Guid? CertificateId { get; set; }
    public decimal Amount { get; set; }
    public DateTime SettlementDate { get; set; }
    public string Kind { get; set; } = "release";
    public Guid? JournalEntryId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

