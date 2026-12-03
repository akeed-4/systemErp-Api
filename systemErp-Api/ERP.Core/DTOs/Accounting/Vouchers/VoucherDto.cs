namespace ERP.Core.DTOs.Accounting;

public partial class VoucherDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public VoucherType Type { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    /// <summary>ضريبة القيمة المضافة المتضمَّنة في المبلغ (لمصروف/إيراد مباشر، لا لسداد عميل أو مورد).</summary>
    public decimal VatAmount { get; set; }
    /// <summary>مركز تكلفة الحساب المقابل (مصروف أو إيراد مباشر)؛ يُحفظ مع السند وينتقل لسطر الحساب في قيده.</summary>
    public Guid? CostCenterId { get; set; }
    /// <summary>اسم موقع السند للطباعة (للعرض فقط): موقعه، وإلا موقع أول فاتورة موزَّع عليها.</summary>
    public string? SiteName { get; set; }
    public string AmountInWordsAr { get; set; } = string.Empty;
    public string PartyName { get; set; } = string.Empty;
    public string PartyAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (PartyAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? PartyAccountId { get; set; }
    public string TreasuryAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (TreasuryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TreasuryAccountId { get; set; }
    public string PaymentMethod { get; set; } = "cash";
    /// <summary>رمز طريقة الدفع المختارة؛ فارغ = سند قديم.</summary>
    public string? PaymentMethodCode { get; set; }
    public bool IsSplitPayment { get; set; }
    public string? ReferenceNumber { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid? JournalEntryId { get; set; }
    public string ReceivedOrPaidBy { get; set; } = string.Empty;
    public Guid? DepositVehicleId { get; set; }
    public Guid? DepositCustomerId { get; set; }
    /// <summary>open | applied (null لغير العربون).</summary>
    public string? DepositStatus { get; set; }
    public Guid? DepositContractId { get; set; }
    public List<VoucherPaymentSplitDto> PaymentSplits { get; set; } = new();
    /// <summary>توزيع السند على فواتير آجلة للطرف (سداد كلي أو جزئي)؛ الباقي دفعة مقدمة.</summary>
    public List<VoucherAllocationDto> Allocations { get; set; } = new();
    public bool IsCompound { get; set; }
    /// <summary>سطور السند المركّب بترتيبها.</summary>
    public List<VoucherLineDto> Lines { get; set; } = new();
}
