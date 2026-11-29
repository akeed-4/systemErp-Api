namespace ERP.Core.DTOs.Accounting;

/// <summary>استبعاد أصل ثابت: بيع (بمتحصَّل يدخل حساب خزينة/بنك) أو شطب (متحصَّل صفر).</summary>
public class DisposeFixedAssetDto
{
    /// <summary>تاريخ الاستبعاد (فارغ = اليوم).</summary>
    public DateTime Date { get; set; }
    public decimal Proceeds { get; set; }
    /// <summary>حساب الخزينة/البنك المستلم للمتحصَّل؛ إلزامي إن كان المتحصَّل أكبر من صفر.</summary>
    public string? TreasuryAccountCode { get; set; }
    /// <summary>المرجع الثابت للحساب (TreasuryAccountCode رمز للعرض). فارغ = يُحل من الرمز.</summary>
    public Guid? TreasuryAccountId { get; set; }
    /// <summary>طريقة الدفع المختارة (جدول طرق الدفع): حسابها المرتبط يُقدَّم على TreasuryAccountCode.</summary>
    public string? PaymentMethodCode { get; set; }
    public string? Notes { get; set; }
}
