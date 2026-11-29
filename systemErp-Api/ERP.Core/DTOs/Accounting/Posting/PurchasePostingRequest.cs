using ERP.Core.Models.Shared;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class PurchasePostingRequest
{
    public string? Module { get; set; }
    /// <summary>تعديل مستند مرحّل: يُستبدل هذا القيد في مكانه (نفس رقمه) بدل إنشاء قيد جديد.</summary>
    public Guid? ReplaceEntryId { get; set; }
    public DateTime Date { get; set; } = SaudiTime.Today;
    public string Description { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public Guid SourceId { get; set; }
    public string SourceNumber { get; set; } = string.Empty;
    public bool IsReturn { get; set; }

    /// <summary>حساب المورد (ذمم دائنة). فارغ = الحساب الافتراضي 211.</summary>
    public string? PartyAccountCode { get; set; }
    /// <summary>المعرّف الثابت للحساب أعلاه (المرجع؛ الرمز للعرض).</summary>
    public Guid? PartyAccountId { get; set; }
    /// <summary>حساب المخزون/المشتريات المدين. فارغ = مخزون البضاعة 1141.</summary>
    public string? InventoryAccountCode { get; set; }
    /// <summary>المعرّف الثابت للحساب أعلاه (المرجع؛ الرمز للعرض).</summary>
    public Guid? InventoryAccountId { get; set; }
    /// <summary>موقع المستند: حساب مخزونه (إن حُدِّد) بعد الحساب اليدوي أعلاه وقبل حساب الإعدادات. فارغ = الافتراضي.</summary>
    public Guid? WarehouseId { get; set; }

    /// <summary>صافي المستند قبل الضريبة (مخزون + خدمات)؛ عليه تُحسب ذمة المورد.</summary>
    public decimal NetAmount { get; set; }
    /// <summary>الجزء غير المخزني (خدمات ومصروفات): يُحمَّل على حساب مصروف لا على المخزون.</summary>
    public decimal ExpenseAmount { get; set; }
    public string? ExpenseAccountCode { get; set; }
    /// <summary>المعرّف الثابت للحساب أعلاه (المرجع؛ الرمز للعرض).</summary>
    public Guid? ExpenseAccountId { get; set; }
    /// <summary>
    /// قيمة المخزون الفعلية إن اختلفت عن صافي الأصناف (مرتجع مشتريات يخرج بالتكلفة الحالية لا بسعر الشراء)؛
    /// الفرق يُرحَّل إلى حساب فروق أسعار المشتريات. فارغ = صافي المستند ناقص الخدمات.
    /// </summary>
    public decimal? InventoryAmount { get; set; }
    /// <summary>حساب فرق السعر (المخزون الدفتري − صافي الأصناف). فارغ = فروق أسعار المشتريات 514؛ وبالتكلفة المعيارية حساب فروقها من السياسة.</summary>
    public string? VarianceAccountCode { get; set; }
    /// <summary>المعرّف الثابت للحساب أعلاه (المرجع؛ الرمز للعرض).</summary>
    public Guid? VarianceAccountId { get; set; }
    public decimal VatAmount { get; set; }
    public List<PaymentPosting> Payments { get; set; } = new();
    /// <summary>مركز المستند كله حين لا يُرسل توزيع على المراكز.</summary>
    public Guid? CostCenterId { get; set; }
    /// <summary>
    /// توزيع الصافي والخدمات والمخزون على مراكز تكلفة الأسطر (مجاميعها = مبالغ المستند)؛ فارغ = المستند كله على CostCenterId.
    /// </summary>
    public List<PurchaseCostCenterShare> CostCenterShares { get; set; } = new();
    /// <summary>مراكز اختارها المستخدم لحسابات قيد المستند (انظر <see cref="GenericPostingRequest.CostCenterByAccount"/>).</summary>
    public Dictionary<string, Guid> CostCenterByAccount { get; set; } = new();
}
