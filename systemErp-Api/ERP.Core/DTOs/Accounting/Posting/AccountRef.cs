namespace ERP.Core.DTOs.Accounting;

/// <summary>
/// مرجع حساب في بناء القيد (docs/accountid-migration، المرحلة 4ب): المعرّف الثابت هو المرجع، والرمز للعرض والتحقق من الاتساق.
/// المعرّف يُؤخذ من مصدره (المستند، الإعداد، الموقع، طريقة الدفع، ربط حساب النظام)، لا من البحث بالرمز.
/// </summary>
public readonly record struct AccountRef(string Code, Guid? Id = null)
{
    /// <summary>رمز بلا معرّف (مسار قديم أو مدخل يدوي): يحله المحرك بالرمز.</summary>
    public static implicit operator AccountRef(string code) => new(code);

    /// <summary>من حقلي مصدر واحد (رمز ومعرّف متسقين بالحفظ)؛ null إن كانا فارغين.</summary>
    public static AccountRef? Of(string? code, Guid? id)
        => id != null || !string.IsNullOrWhiteSpace(code) ? new AccountRef(code?.Trim() ?? string.Empty, id) : null;

    public override string ToString() => Code;
}
