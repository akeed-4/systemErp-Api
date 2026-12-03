namespace ERP.Core.DTOs.Accounting;

/// <summary>سطر سند مركّب: حساب مقابل بمبلغه وبيانه، واختيارياً فاتورة آجلة يسددها (حساب عميل/مورد).</summary>
public partial class VoucherLineDto
{
    public Guid Id { get; set; }
    public int LineNo { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (الرمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? AccountId { get; set; }
    /// <summary>يملؤه السرفر من الدليل.</summary>
    public string? AccountName { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    /// <summary>ضريبة متضمَّنة في مبلغ السطر (مصروف/إيراد مباشر فقط).</summary>
    public decimal VatAmount { get; set; }
    public Guid? CostCenterId { get; set; }
    public Guid? InvoiceId { get; set; }
    /// <summary>يملؤه السرفر.</summary>
    public string? InvoiceNumber { get; set; }
}
