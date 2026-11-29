using ERP.Core.Models.Shared;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class VoucherPostingRequest
{
    public string? Module { get; set; }
    public DateTime Date { get; set; } = SaudiTime.Today;
    public string Description { get; set; } = string.Empty;
    public Guid VoucherId { get; set; }
    public string VoucherNumber { get; set; } = string.Empty;
    public VoucherType Type { get; set; }
    public string PartyAccountCode { get; set; } = string.Empty;
    /// <summary>المعرّف الثابت للحساب أعلاه (المرجع؛ الرمز للعرض).</summary>
    public Guid? PartyAccountId { get; set; }
    /// <summary>حسابات الخزينة المستلم/المصروف عبرها (مجموعها = المبلغ).</summary>
    public List<PaymentPosting> Treasury { get; set; } = new();
    /// <summary>الضريبة المتضمَّنة في المبلغ: مدخلات لسند الصرف ومخرجات لسند القبض؛ الطرف يُقيَّد بالصافي.</summary>
    public decimal VatAmount { get; set; }
    /// <summary>مركز تكلفة سطر الحساب المقابل (المصروف أو الإيراد المباشر)؛ الخزينة والضريبة بلا مركز.</summary>
    public Guid? CostCenterId { get; set; }
}
