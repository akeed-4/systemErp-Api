namespace ERP.Core.DTOs.Accounting;

public partial class AccountDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public AccountCategory Type { get; set; }
    public string? ParentCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ParentCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ParentAccountId { get; set; }
    public int Level { get; set; }
    public decimal Balance { get; set; }
    public bool IsDebitNature { get; set; }
    public bool IsSystem { get; set; }
    /// <summary>رئيسي (تجميعي) أو فرعي (حركة).</summary>
    public bool IsGroup { get; set; }
    public string? Currency { get; set; }
    public LinkedEntityType? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    public string? Notes { get; set; }
    public CostCenterPolicy CostCenterPolicy { get; set; } = CostCenterPolicy.Optional;
    /// <summary>تصنيف القوائم الصريح (null = يرث من الأب).</summary>
    public AccountStatementSection? StatementSection { get; set; }
    public Guid? DefaultCostCenterId { get; set; }
    public bool IsActive { get; set; } = true;
}
