
namespace ERP.Core.Models.Accounting;

public class Account : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public AccountCategory Type { get; set; }
    public string? ParentCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ParentCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ParentAccountId { get; set; }
    public int Level { get; set; }
    public decimal Balance { get; set; }
    public bool IsDebitNature { get; set; }
    public bool IsSystem { get; set; }
    /// <summary>حساب رئيسي (تجميعي): يقبل حسابات فرعية تحته ولا يُرحَّل عليه قيد. الفرعي (false) حساب حركة بلا أبناء.</summary>
    public bool IsGroup { get; set; }
    public string? Currency { get; set; }
    public LinkedEntityType? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    public string? Notes { get; set; }
    /// <summary>هل يُحلَّل الحساب بمركز تكلفة عند الترحيل (غير مستخدم / اختياري / إلزامي).</summary>
    public CostCenterPolicy CostCenterPolicy { get; set; } = CostCenterPolicy.Optional;
    /// <summary>تصنيف القوائم المالية الصريح (null = يرث من الأب)؛ مستقل عن الرمز فلا يتغير بنقل الحساب أو إعادة ترقيمه.</summary>
    public AccountStatementSection? StatementSection { get; set; }
    /// <summary>المركز الافتراضي للحساب: يُسند لسطر القيد على الحساب إن جاء بلا مركز (لا يُستخدم مع «غير مستخدم»).</summary>
    public Guid? DefaultCostCenterId { get; set; }
    /// <summary>حالة الحساب: الموقوف يبقى في الشجرة والتقارير ولا يُرحَّل عليه قيد جديد.</summary>
    public bool IsActive { get; set; } = true;
    /// <summary>رمز تزامن (rowversion): ترحيلان متزامنان على الحساب نفسه لا يُضيِّع أحدهما أثر الآخر على الرصيد.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public virtual ICollection<Account> Children { get; set; } = new List<Account>();
}
