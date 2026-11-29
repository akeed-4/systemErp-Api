namespace ERP.Core.Models.Accounting;

/// <summary>
/// سجل نقل حساب إلى أب جديد وإعادة ترقيمه هو وأبنائه (docs/accountid-migration، المرحلة 8). النقل يغيّر الرموز والأب فقط:
/// الأرصدة والقيود والحركات والتواريخ كما هي، وسطور القيود تحتفظ بلقطة رمزها التاريخي.
/// </summary>
public class AccountMoveLog : BaseEntity
{
    public Guid AccountId { get; set; }
    public Guid? OldParentAccountId { get; set; }
    public Guid? NewParentAccountId { get; set; }
    public string OldCode { get; set; } = string.Empty;
    public string NewCode { get; set; } = string.Empty;
    /// <summary>كل حساب أُعيد ترقيمه (الحساب وأبناؤه): JSON بمصفوفة {accountId, oldCode, newCode}.</summary>
    public string Changes { get; set; } = "[]";
    public int AccountsRenumbered { get; set; }
    public string? Reason { get; set; }
    public string MovedBy { get; set; } = string.Empty;
}
