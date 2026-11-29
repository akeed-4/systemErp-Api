namespace ERP.Core.DTOs.Accounting;

public partial class CreateAccountDto
{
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
    /// <summary>رئيسي (تجميعي) أو فرعي؛ فارغ = يبقى كما هو عند التعديل، و«فرعي» عند الإنشاء.</summary>
    public bool? IsGroup { get; set; }
    public string? Currency { get; set; }
    public LinkedEntityType? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    /// <summary>
    /// جوال ورقم ضريبي اختياريان للعميل أو المورد الذي يُنشأ تلقائياً مع حساب فرعي تحت مجموعته (يُكمَلان لاحقاً من شاشته).
    /// </summary>
    public string? EntityPhone { get; set; }
    public string? EntityVatNumber { get; set; }
    public string? Notes { get; set; }
    /// <summary>فارغ = يبقى إعداد الحساب كما هو عند التعديل، و«اختياري» عند الإنشاء.</summary>
    public CostCenterPolicy? CostCenterPolicy { get; set; }
    /// <summary>تصنيف القوائم الصريح؛ في التعديل الفارغ يُبقي القائم (لا يمسحه).</summary>
    public AccountStatementSection? StatementSection { get; set; }
    /// <summary>المركز الافتراضي للحساب؛ فارغ = بلا مركز افتراضي.</summary>
    public Guid? DefaultCostCenterId { get; set; }
    /// <summary>فارغ = تبقى حالة الحساب كما هي عند التعديل، و«فعّال» عند الإنشاء.</summary>
    public bool? IsActive { get; set; }
}
