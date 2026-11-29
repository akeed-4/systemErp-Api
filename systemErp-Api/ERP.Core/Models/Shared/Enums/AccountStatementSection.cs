namespace ERP.Core.Models.Shared;

/// <summary>
/// تصنيف الحساب في القوائم المالية مستقلاً عن رمزه (docs/accountid-migration، المرحلة 5). على الحساب قيمة صريحة أو null = يرث من أبيه؛
/// وما لا يرث شيئاً يأخذ الافتراضي لنوعه (أصل متداول، التزام متداول، حقوق ملكية، إيراد، مصروف آخر). نقل الحساب أو إعادة ترقيمه لا يغيّر تصنيفه.
/// </summary>
public enum AccountStatementSection
{
    CurrentAsset = 1,
    NonCurrentAsset = 2,
    CurrentLiability = 3,
    NonCurrentLiability = 4,
    Equity = 5,
    Revenue = 6,
    /// <summary>تكلفة المبيعات (كان: مصروف تحت 51).</summary>
    CostOfSales = 7,
    /// <summary>مصروفات تشغيلية (كان: تحت 52).</summary>
    OperatingExpense = 8,
    OtherExpense = 9,
}
