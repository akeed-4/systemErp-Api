namespace ERP.Core.DTOs.Shared;

public partial class WarehouseDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    /// <summary>الفرع الذي يتبعه الموقع.</summary>
    public Guid BranchId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public string? Phone { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "active";
    public string? InventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (InventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? InventoryAccountId { get; set; }
    /// <summary>حسابات الموقع الخاصة (للعرض؛ تُنشأ تلقائياً ولا تُرسَل في الحفظ).</summary>
    public string? SalesAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (SalesAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? SalesAccountId { get; set; }
    public string? CogsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (CogsAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? CogsAccountId { get; set; }
    public string? CashAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (CashAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? CashAccountId { get; set; }
    public string? ShortageAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (ShortageAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? ShortageAccountId { get; set; }
    public string? SurplusAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (SurplusAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? SurplusAccountId { get; set; }
    public string? OpeningInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (OpeningInventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? OpeningInventoryAccountId { get; set; }
    public string? EndingInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (EndingInventoryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? EndingInventoryAccountId { get; set; }
}
