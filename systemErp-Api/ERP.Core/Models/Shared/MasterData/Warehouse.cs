
namespace ERP.Core.Models.Shared;

/// <summary>
/// الموقع التشغيلي (المعرض/المحل/موقع العمل)، ويظهر في الواجهة باسم «موقع». يتبع فرعاً واحداً (<see cref="BranchId"/>)،
/// وله حساباته المحاسبية الخاصة وأرصدة مخزونه. (اسم الصنف Warehouse تاريخي ويُبقى عليه لتقليل التعديلات.)
/// </summary>
public class Warehouse : BaseEntity
{
    /// <summary>الفرع الذي يتبعه الموقع (من النشاط نفسه). نقل الموقع بين الفروع لا يغيّر حساباته ولا قيوده.</summary>
    public Guid BranchId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public string? Phone { get; set; }
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "active"; // active | inactive
    /// <summary>حساب مخزون الموقع؛ فارغ = حساب المخزون في إعدادات الحسابات. الحساب اليدوي في المستند يتقدم عليه.</summary>
    public string? InventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل InventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? InventoryAccountId { get; set; }
    /// <summary>
    /// حسابات الموقع الخاصة (تُنشأ تلقائياً للموقع الإضافي باسمه): مبيعاته تحت المبيعات، وتكلفة إيراده تحت تكلفة المبيعات، وصندوقه تحت
    /// النقدية. فارغ = حساب الإعدادات (الموقع الرئيسي). الحساب المحدد في المستند أو سطره يتقدم عليها.
    /// </summary>
    public string? SalesAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل SalesAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? SalesAccountId { get; set; }
    public string? CogsAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل CogsAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? CogsAccountId { get; set; }
    public string? CashAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل CashAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? CashAccountId { get; set; }
    /// <summary>عجز وزيادة مخزون الموقع (فروق الجرد المستمر): تُنشأ لكل موقع حتى الرئيسي تحت مجموعة حسابي الإعدادات. فارغ = حساب الإعدادات.</summary>
    public string? ShortageAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل ShortageAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? ShortageAccountId { get; set; }
    public string? SurplusAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل SurplusAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? SurplusAccountId { get; set; }
    /// <summary>
    /// بضاعة أول المدة وآخرها للموقع الإضافي (الجرد الدوري): تُنشآن تلقائياً باسمه بجوار حسابي الإعدادات في تكلفة المبيعات، ويقابل بهما قيدُ الجرد
    /// الدوري حسابَ مخزون الموقع. الرئيسي على حسابي الإعدادات. فارغ = حساب الإعدادات.
    /// </summary>
    public string? OpeningInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل OpeningInventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? OpeningInventoryAccountId { get; set; }
    public string? EndingInventoryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (يحل محل EndingInventoryAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? EndingInventoryAccountId { get; set; }
}
