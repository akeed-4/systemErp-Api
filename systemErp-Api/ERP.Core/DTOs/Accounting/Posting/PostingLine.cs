using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

/// <summary>
/// سطر ترحيل. الحساب بمعرّفه الثابت (AccountId) أو برمزه الحالي (AccountCode)؛ إن أُعطيا معاً فيجب أن يدلا على الحساب نفسه.
/// المحرك يعيد السطر بالحقلين كليهما (الرمز الحالي)، ويحفظ في سطر القيد المعرّف مع لقطة الرمز والاسم.
/// </summary>
public record PostingLine(string AccountCode, decimal Debit, decimal Credit, string? Notes = null, Guid? CostCenterId = null, Guid? AccountId = null)
{
    /// <summary>سطر على مرجع حساب (معرّفه ورمزه من المصدر نفسه). مع رمز نصي يُختار المُنشئ الأساسي، فلا يتغير سلوك المسار القديم.</summary>
    public PostingLine(AccountRef account, decimal debit, decimal credit, string? notes = null, Guid? costCenterId = null)
        : this(account.Code, debit, credit, notes, costCenterId, account.Id) { }

    /// <summary>سطر على مرجع حساب (معرّفه ورمزه من المصدر نفسه).</summary>
    public static PostingLine For(AccountRef account, decimal debit, decimal credit, string? notes = null, Guid? costCenterId = null)
        => new(account.Code, debit, credit, notes, costCenterId, account.Id);
}
