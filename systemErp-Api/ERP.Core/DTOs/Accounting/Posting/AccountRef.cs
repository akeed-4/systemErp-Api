namespace ERP.Core.DTOs.Accounting;

/// <summary>
/// مرجع حساب في بناء القيد (docs/accountid-migration، المرحلة 4ب): المعرّف الثابت هو المرجع، والرمز للعرض والتحقق من الاتساق.
/// المعرّف يُؤخذ من مصدره (المستند، الإعداد، الموقع، طريقة الدفع، ربط حساب النظام)، لا من البحث بالرمز.
/// </summary>
public readonly record struct AccountRef(string Code, Guid? Id = null)
{
    // لا تحويل ضمني من نص: كان يجعل null في تعبير شرطي (cond ? ref : null) مرجعاً فارغاً غير null.
    // الرمز وحده صريح: new AccountRef(code) (مدخل يدوي أو مسار قديم يحله المحرك بالرمز).

    /// <summary>من حقلي مصدر واحد (رمز ومعرّف متسقين بالحفظ)؛ null إن كانا فارغين.</summary>
    public static AccountRef? Of(string? code, Guid? id)
        => id != null || !string.IsNullOrWhiteSpace(code) ? new AccountRef(code?.Trim() ?? string.Empty, id) : default(AccountRef?);

    /// <summary>الحساب نفسه: بالمعرّف إن عُرف للطرفين، وإلا بالرمز.</summary>
    public bool SameAs(AccountRef other)
        => Id != null && other.Id != null ? Id == other.Id : string.Equals(Code, other.Code, StringComparison.OrdinalIgnoreCase);

    public override string ToString() => Code;
}
