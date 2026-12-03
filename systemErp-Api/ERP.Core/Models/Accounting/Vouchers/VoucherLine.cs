namespace ERP.Core.Models.Accounting;

/// <summary>
/// سطر في سند قبض/صرف مركّب: حساب مقابل بمبلغه وبيانه، يُرحَّل سطراً مستقلاً في قيد السند مقابل الخزينة.
/// السطر على حساب عميل/مورد قد يُربط بفاتورة آجلة له (سداد لها)، وبلا فاتورة يكون دفعة مقدمة على حسابه.
/// </summary>
public class VoucherLine : BaseEntity
{
    public Guid VoucherId { get; set; }
    /// <summary>ترتيب السطر في السند (للعرض والطباعة).</summary>
    public int LineNo { get; set; }
    /// <summary>رمز الحساب المقابل (للعرض؛ يتبع الحساب عند إعادة الترقيم).</summary>
    public string AccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب المقابل.</summary>
    public Guid? AccountId { get; set; }
    /// <summary>اسم الحساب وقت الحفظ (للطباعة).</summary>
    public string AccountName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>مبلغ السطر شاملاً ضريبته إن وُجدت.</summary>
    public decimal Amount { get; set; }
    /// <summary>ضريبة متضمَّنة في مبلغ السطر (مصروف/إيراد مباشر فقط، لا لسداد ذمة).</summary>
    public decimal VatAmount { get; set; }
    public Guid? CostCenterId { get; set; }
    /// <summary>الفاتورة الآجلة التي يسددها السطر (حساب عميل/مورد فقط)؛ تُسجَّل معها توزيعة على السند.</summary>
    public Guid? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public virtual Voucher Voucher { get; set; } = null!;
}
