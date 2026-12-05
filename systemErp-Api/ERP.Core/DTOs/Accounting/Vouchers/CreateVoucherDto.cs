namespace ERP.Core.DTOs.Accounting;

public partial class CreateVoucherDto
{
    /// <summary>معرّف طلب الإنشاء يولّده النموذج عند فتحه ويعيد إرساله مع كل محاولة: إعادة الطلب نفسه تُرجع المستند الأول ولا تُنشئ نسخة ثانية (AUD-04).</summary>
    public Guid? ClientRequestId { get; set; }

    public string? Module { get; set; }
    /// <summary>الرقم اليدوي (يُعتمد فقط إن كان نوع السند مضبوطاً يدوياً).</summary>
    public string VoucherNumber { get; set; } = string.Empty;
    /// <summary>داخلي: سند ينشئه النظام فيبقى ترقيمه تلقائياً دائماً.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool SystemGenerated { get; set; }
    public VoucherType Type { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    /// <summary>ضريبة القيمة المضافة المتضمَّنة في المبلغ (لمصروف/إيراد مباشر، لا لسداد عميل أو مورد).</summary>
    public decimal VatAmount { get; set; }
    /// <summary>مركز تكلفة الحساب المقابل (مصروف أو إيراد مباشر)؛ يُحفظ مع السند وينتقل لسطر الحساب في قيده.</summary>
    public Guid? CostCenterId { get; set; }
    public string AmountInWordsAr { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string PartyAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (PartyAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? PartyAccountId { get; set; }
    public string TreasuryAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (TreasuryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TreasuryAccountId { get; set; }
    public string PaymentMethod { get; set; } = "cash";
    /// <summary>رمز طريقة الدفع المختارة: يحدّد حساب الخزينة ونوع الدفع في السرفر (يُقدَّم على TreasuryAccountCode).</summary>
    public string? PaymentMethodCode { get; set; }
    public bool IsSplitPayment { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? JournalEntryId { get; set; }
    public string ReceivedOrPaidBy { get; set; } = string.Empty;
    /// <summary>سند عربون: المركبة المحجوزة (قبض فقط). الحساب المقابل يُحدَّد في السرفر (عربونات العملاء).</summary>
    public Guid? DepositVehicleId { get; set; }
    public Guid? DepositCustomerId { get; set; }
    public List<VoucherPaymentSplitDto> PaymentSplits { get; set; } = new();
    /// <summary>توزيع السند على فواتير آجلة للطرف (سداد كلي أو جزئي)؛ الباقي دفعة مقدمة.</summary>
    public List<VoucherAllocationDto> Allocations { get; set; } = new();
    /// <summary>سند مركّب: الحسابات المقابلة في Lines، والمبلغ والضريبة والتوزيع على الفواتير تُشتق منها في السرفر.</summary>
    public bool IsCompound { get; set; }
    public List<VoucherLineDto> Lines { get; set; } = new();
}
