namespace ERP.Core.DTOs.Accounting;

/// <summary>طلب نقل حساب إلى أب جديد (بالمعرّف)، برمز جديد اختياري (فارغ = التالي تحت الأب الجديد).</summary>
public class AccountMoveRequest
{
    public Guid NewParentAccountId { get; set; }
    public string? NewCode { get; set; }
    public string? Reason { get; set; }
}

/// <summary>معاينة النقل أو نتيجته: كل حساب يتغير رمزه، وما يمنع التنفيذ إن وُجد.</summary>
public class AccountMovePreviewDto
{
    public Guid AccountId { get; set; }
    public string OldCode { get; set; } = string.Empty;
    public string NewCode { get; set; } = string.Empty;
    public Guid? OldParentAccountId { get; set; }
    public Guid NewParentAccountId { get; set; }
    public string NewParentCode { get; set; } = string.Empty;
    public bool IntegrityPassed { get; set; }
    public bool CanMove { get; set; }
    public List<string> Problems { get; set; } = new();
    public List<AccountRenumberItemDto> Items { get; set; } = new();
    /// <summary>بعد التنفيذ: سجل النقل.</summary>
    public Guid? MoveLogId { get; set; }
}

public class AccountRenumberItemDto
{
    public Guid AccountId { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string OldCode { get; set; } = string.Empty;
    public string NewCode { get; set; } = string.Empty;
    public int OldLevel { get; set; }
    public int NewLevel { get; set; }
    public decimal Balance { get; set; }
}

public class AccountMoveLogDto
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string OldCode { get; set; } = string.Empty;
    public string NewCode { get; set; } = string.Empty;
    public Guid? OldParentAccountId { get; set; }
    public Guid? NewParentAccountId { get; set; }
    public int AccountsRenumbered { get; set; }
    public string Changes { get; set; } = "[]";
    public string? Reason { get; set; }
    public string MovedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
