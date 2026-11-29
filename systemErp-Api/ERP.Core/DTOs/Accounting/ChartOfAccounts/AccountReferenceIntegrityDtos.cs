namespace ERP.Core.DTOs.Accounting;

/// <summary>نتيجة فحص سلامة مراجع الحسابات للمنشأة (docs/accountid-migration): ناجح = لا مرجع بالرمز غير محلول ولا متعارض.</summary>
public class AccountReferenceIntegrityReport
{
    public bool Passed { get; set; }
    public int IssueCount { get; set; }
    public List<AccountReferenceIssueGroupDto> ByColumn { get; set; } = new();
    /// <summary>أول المشاكل (للعرض)؛ العدد الكامل في IssueCount.</summary>
    public List<AccountReferenceIssueDto> Issues { get; set; } = new();
}

public class AccountReferenceIssueGroupDto
{
    public string TableName { get; set; } = string.Empty;
    public string CodeColumn { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class AccountReferenceIssueDto
{
    public string TableName { get; set; } = string.Empty;
    public string CodeColumn { get; set; } = string.Empty;
    public string IdColumn { get; set; } = string.Empty;
    public Guid RowId { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
