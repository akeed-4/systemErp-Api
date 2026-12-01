namespace ERP.Core.DTOs.Accounting;

/// <summary>
/// تقرير فحص حسابات فئات الأصول الثابتة: لكل حساب حركة تحت الأصول الثابتة المادية (121) حسابا إهلاكه المرتبطان أو ما ينقصه،
/// والحسابات اليدوية تحت مجمع الإهلاك ومصروف الإهلاك التي يمكن ربطها يدوياً.
/// </summary>
public class FixedAssetAccountsReportDto
{
    public List<FixedAssetAccountStatusDto> Accounts { get; set; } = new();
    /// <summary>حسابات حركة غير مرتبطة تحت مجمع الإهلاك أو مصروف الإهلاك، صالحة للربط اليدوي.</summary>
    public List<FixedAssetAccountCandidateDto> Candidates { get; set; } = new();
    /// <summary>هل يقبل مجمع الإهلاك (122) حسابات فرعية؟ لا = مستخدم مباشرة (قيود أو أصول أو إعداد)، فتبقى الأصول عليه.</summary>
    public bool AccumulatedParentAvailable { get; set; }
    /// <summary>هل يقبل مصروف الإهلاك (523) حسابات فرعية؟</summary>
    public bool ExpenseParentAvailable { get; set; }
    public string AccumulatedParentCode { get; set; } = string.Empty;
    public string ExpenseParentCode { get; set; } = string.Empty;
    /// <summary>عدد الحسابات الناقصة (دور واحد = حساب واحد) قبل التنفيذ أو بعده.</summary>
    public int MissingCount { get; set; }
    /// <summary>عدد الحسابات التي أُنشئت في هذا التنفيذ (صفر للفحص).</summary>
    public int CreatedCount { get; set; }
}

public class FixedAssetAccountStatusDto
{
    public Guid AssetAccountId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public FixedAssetAccountRefDto? Accumulated { get; set; }
    public FixedAssetAccountRefDto? Expense { get; set; }
    /// <summary>عدد الأصول المسجلة على الحساب.</summary>
    public int AssetCount { get; set; }
}

public class FixedAssetAccountRefDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
}

public class FixedAssetAccountCandidateDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    /// <summary>accumulated أو expense.</summary>
    public string Role { get; set; } = string.Empty;
}

/// <summary>ربط حساب قائم تحت مجمع الإهلاك و/أو مصروف الإهلاك بحساب فئة أصل؛ الحقل الفارغ لا يُغيَّر.</summary>
public class LinkFixedAssetAccountsRequest
{
    public Guid AssetAccountId { get; set; }
    public Guid? AccumulatedAccountId { get; set; }
    public Guid? ExpenseAccountId { get; set; }
}
