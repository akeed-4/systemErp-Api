using ERP.Core.Models.Accounting.Projects;

namespace ERP.Core.DTOs.Accounting.Projects;

public sealed class SaveProjectDto
{
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public Guid CustomerId { get; set; }
    public string? ContractNumber { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public Guid? AgreementId { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public decimal ContractValue { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public Guid? CostCenterId { get; set; }
    public string? Notes { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public Guid? Version { get; set; }
    /// <summary>مصدر قيمة العقد: items (افتراضي) أو manual؛ فارغ في التعديل = كما هو.</summary>
    public string? ContractValueMode { get; set; }
    public string? ContractValueOverrideReason { get; set; }
    // بيانات الفوترة والطباعة
    public Guid? BillingBankId { get; set; }
    public string? CustomerVendorNumber { get; set; }
    public string? BillingZone { get; set; }
    public string? SignatoryName { get; set; }
    public string? SignatoryTitle { get; set; }
    public string? PreparerName { get; set; }
    public string? PreparerTitle { get; set; }
    public string? ClientApprovalRoles { get; set; }
}

public sealed class SetProjectStatusDto { public string? Status { get; set; } }

public class ProjectListRowDto
{
    public Guid Id { get; set; }
    public string ProjectNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? ContractNumber { get; set; }
    public decimal ContractValue { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public decimal CertifiedWorkValue { get; set; }
    public decimal ApprovedCertificates { get; set; }
    public decimal InvoicedAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal CollectionBalance { get; set; }
    public decimal CompletionPercent { get; set; }
    public string Status { get; set; } = ProjectStatuses.Draft;
}

public sealed class ProjectDto : ProjectListRowDto
{
    public string? Description { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public Guid? AgreementId { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? DeliveryDate { get; set; }
    public string CurrencyCode { get; set; } = "SAR";
    public Guid? CostCenterId { get; set; }
    public string? Notes { get; set; }
    public Guid Version { get; set; }
    /// <summary>المستخدم المسند إليه المشروع: يُعاد مع الحفظ كما هو (التعديل يضبطه من الطلب، فغيابه يمسح الإسناد).</summary>
    public Guid? AssignedToUserId { get; set; }
    public string ContractValueMode { get; set; } = ProjectContractValueModes.Items;
    public string? ContractValueOverrideReason { get; set; }
    /// <summary>إجمالي بنود جدول الكميات النشطة (قبل الضريبة)، والفرق = قيمة العقد − هذا الإجمالي.</summary>
    public decimal ItemsTotal { get; set; }
    public int ActiveItemCount { get; set; }
    public Guid? BillingBankId { get; set; }
    public string? CustomerVendorNumber { get; set; }
    public string? BillingZone { get; set; }
    public string? SignatoryName { get; set; }
    public string? SignatoryTitle { get; set; }
    public string? PreparerName { get; set; }
    public string? PreparerTitle { get; set; }
    public string? ClientApprovalRoles { get; set; }
    public decimal AdvanceBalance { get; set; }
    public decimal RetentionBalance { get; set; }
}

public class SaveProjectItemDto
{
    public Guid? Id { get; set; }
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

public sealed class ProjectItemDto : SaveProjectItemDto
{
    public Guid ItemId { get; set; }
}

public sealed class SaveDeductionRuleDto
{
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

public class SaveProjectFinancialSettingsDto
{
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
    public List<SaveDeductionRuleDto> DeductionRules { get; set; } = new();
}

public sealed class ProjectFinancialSettingsDto : SaveProjectFinancialSettingsDto
{
    public int VersionNumber { get; set; }
    public DateTime EffectiveAt { get; set; }
}

public sealed class SaveProjectAdvanceDto
{
    public DateTime AdvanceDate { get; set; }
    public decimal AmountBeforeVat { get; set; }
    public string? Notes { get; set; }
}

public sealed class ProjectAdvanceDto
{
    public Guid Id { get; set; }
    public string AdvanceNumber { get; set; } = string.Empty;
    public DateTime AdvanceDate { get; set; }
    public decimal AmountBeforeVat { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal RecoveredAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal RemainingBalance { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public sealed class SaveCertificateDto
{
    public DateTime CertificateDate { get; set; }
    public DateTime? PeriodFrom { get; set; }
    public DateTime? PeriodTo { get; set; }
    public string? Notes { get; set; }
    public List<SaveCertificateItemDto> Items { get; set; } = new();
    public List<SaveCertificateDeductionDto> ManualDeductions { get; set; } = new();
}

public sealed class SaveCertificateItemDto
{
    public Guid ProjectItemId { get; set; }
    public decimal CurrentQuantity { get; set; }
}

public sealed class SaveCertificateDeductionDto
{
    public string Type { get; set; } = ProjectDeductionTypes.Other;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? ManualReason { get; set; }
}

public sealed class CertificateActionDto { public string? Note { get; set; } }

/// <summary>فوترة مستند مشروع (مستخلص معتمد أو دفعة مقدمة): تاريخ الفاتورة، والفارغ = اليوم (أو تاريخ المستخلص).</summary>
public sealed class ProjectInvoiceRequestDto { public DateTime? Date { get; set; } }

/// <summary>الإفراج عن محتجزات المشروع: المبلغ الفارغ = كامل الرصيد المحتجز.</summary>
public sealed class ReleaseProjectRetentionDto
{
    public decimal? Amount { get; set; }
    public DateTime? Date { get; set; }
    public string? Notes { get; set; }
}

public sealed class ProjectCertificateDto
{
    public Guid Id { get; set; }
    /// <summary>المشروع (يُملأ في سجل مستخلصات كل المشاريع؛ فارغ في سجل المشروع الواحد).</summary>
    public Guid? ProjectId { get; set; }
    public string? ProjectNumber { get; set; }
    public string? ProjectName { get; set; }
    public string? ProjectNameEn { get; set; }
    public int SequenceNumber { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public DateTime CertificateDate { get; set; }
    public DateTime? PeriodFrom { get; set; }
    public DateTime? PeriodTo { get; set; }
    public string Status { get; set; } = string.Empty;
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
    public string CollectionStatus { get; set; } = "uncollected";
    public string? Notes { get; set; }
    public string? ReturnNote { get; set; }
    /// <summary>استرداد الدفعة المقدمة (قبل الضريبة): يُخصم من الخاضع، فالضريبة على الصافي بعده.</summary>
    public decimal AdvanceRecovery { get; set; }
    /// <summary>من إصدار الإعدادات الذي حُسب به المستخلص: هل تلزمه مرحلة المراجعة ثم مرحلة الاعتماد.</summary>
    /// <summary>ثابتة: لا مرحلة مراجعة (تبقى للتوافق مع الواجهات القديمة).</summary>
    public bool RequiresReview { get; set; }
    public bool RequiresApproval { get; set; } = true;
    /// <summary>المستخدم الحالي منشئ المستخلص المنتظر أو مُصدِره (وليس المالك): لا يملك اعتماده.</summary>
    public bool SelfApprovalBlocked { get; set; }
    public List<ProgressCertificateItemDto> Items { get; set; } = new();
    public List<ProgressCertificateDeductionDto> Deductions { get; set; } = new();
}

public sealed class ProgressCertificateItemDto
{
    public Guid ProjectItemId { get; set; }
    public string? Code { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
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

public sealed class ProgressCertificateDeductionDto
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal BasisAmount { get; set; }
    public decimal Rate { get; set; }
    public decimal Amount { get; set; }
    public string TaxTreatment { get; set; } = string.Empty;
    public string? ManualReason { get; set; }
}

public sealed class ProjectInvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal VatTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal Balance { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
}

public sealed class ProjectCollectionDto
{
    public Guid VoucherId { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string? PaymentMethod { get; set; }
    public string? ReceivedOrPaidBy { get; set; }
}

