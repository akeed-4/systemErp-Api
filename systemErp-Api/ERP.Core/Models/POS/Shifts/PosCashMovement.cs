namespace ERP.Core.Models.POS;

/// <summary>حركة نقدية على درج الكاشير خارج البيع (إيداع/صرف) — تدخل في النقد المتوقع وتُرحَّل بقيد.</summary>
public class PosCashMovement : BaseEntity
{
    public Guid ShiftId { get; set; }
    public PosCashMovementType Type { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    /// <summary>الحساب المقابل للصندوق (صرف: مصروف نثري افتراضياً؛ إيداع: البنك افتراضياً).</summary>
    public string CounterAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (يحل محل CounterAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? CounterAccountId { get; set; }
    /// <summary>حساب النقدية الذي خرج منه/دخل إليه المبلغ (الصندوق افتراضياً).</summary>
    public string CashAccountCode { get; set; } = string.Empty;
    /// <summary>المرجع الثابت للحساب (يحل محل CashAccountCode كمفتاح ربط؛ الرمز للعرض).</summary>
    public Guid? CashAccountId { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    /// <summary>معرّف العملية من الجهاز: إعادة إرسال الحركة نفسها (أوف لاين أو بعد مهلة) لا تُسجّلها مرتين.</summary>
    public string? ClientReference { get; set; }
}
