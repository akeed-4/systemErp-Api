
namespace ERP.Core.Models.Shared;

public class PaymentMethodItem : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Type { get; set; } = "cash"; // cash, card, bank, cheque, credit
    public string LinkedAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (يحل محل LinkedAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? LinkedAccountId { get; set; }
    public string LinkedAccountName { get; set; } = string.Empty;
    public string Icon { get; set; } = "payments";
    public decimal? CommissionPercent { get; set; }
    public bool RequiresReference { get; set; }
    /// <summary>نقطة البيع تحصّل هذه الطريقة عبر جهاز الدفع المربوط فقط (نوع بطاقة).</summary>
    public bool UseCardTerminal { get; set; }
    public string Status { get; set; } = "active";
}
