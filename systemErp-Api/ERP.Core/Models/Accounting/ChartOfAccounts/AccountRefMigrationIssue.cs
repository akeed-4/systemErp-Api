namespace ERP.Core.Models.Accounting;

/// <summary>
/// مرجع حساب بالرمز لم يُحل إلى معرّف حساب في المنشأة نفسها (docs/accountid-migration). يُسجَّل ولا يُخمَّن: لا يُختار حساب بديل،
/// ولا يُغيَّر رصيد ولا مبلغ. يُعاد بناؤه عند كل فحص سلامة، ووجود أي سطر يمنع تغيير الرموز ونقل الحسابات للمنشأة.
/// </summary>
public class AccountRefMigrationIssue : BaseEntity
{
    /// <summary>الجدول صاحب المرجع.</summary>
    public string TableName { get; set; } = string.Empty;
    /// <summary>عمود الرمز القديم.</summary>
    public string CodeColumn { get; set; } = string.Empty;
    /// <summary>عمود المعرّف الجديد.</summary>
    public string IdColumn { get; set; } = string.Empty;
    /// <summary>معرّف السجل صاحب المرجع.</summary>
    public Guid RowId { get; set; }
    /// <summary>الرمز كما هو محفوظ.</summary>
    public string AccountCode { get; set; } = string.Empty;
    /// <summary>not_found: لا حساب بهذا الرمز في المنشأة. mismatch: المعرّف يشير لحساب رمزه الحالي غير المحفوظ (مرجع ربط لا لقطة).</summary>
    public string Reason { get; set; } = string.Empty;
}
