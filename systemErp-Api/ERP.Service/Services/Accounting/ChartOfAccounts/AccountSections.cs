namespace ERP.Service.Services.Accounting;

/// <summary>
/// التصنيف الفعّال للحساب في القوائم (docs/accountid-migration، المرحلة 5): قيمته الصريحة، وإلا أقرب أب له قيمة، وإلا الافتراضي لنوعه.
/// بالشجرة الفعلية (الأب) لا ببداية الرمز.
/// </summary>
internal static class AccountSections
{
    public static AccountStatementSection DefaultFor(AccountCategory type) => type switch
    {
        AccountCategory.Asset => AccountStatementSection.CurrentAsset,
        AccountCategory.Liability => AccountStatementSection.CurrentLiability,
        AccountCategory.Equity => AccountStatementSection.Equity,
        AccountCategory.Revenue => AccountStatementSection.Revenue,
        _ => AccountStatementSection.OtherExpense,
    };

    /// <summary>
    /// التصنيف الفعّال لرمز: <paramref name="explicitOf"/> القيمة الصريحة للرمز، و<paramref name="parentOf"/> رمز أبيه. القيمة الموروثة
    /// لا تُعتمد إلا إن كانت من نوع الحساب نفسه (أصل تحت مجموعة أصول...)، وإلا الافتراضي لنوعه.
    /// </summary>
    public static AccountStatementSection Resolve(string code, AccountCategory type, Func<string, AccountStatementSection?> explicitOf, Func<string, string?> parentOf)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (string? c = code; c != null && seen.Add(c); c = parentOf(c))
            if (explicitOf(c) is { } section) return Fits(section, type) ? section : DefaultFor(type);
        return DefaultFor(type);
    }

    /// <summary>التصنيف الفعّال لكل حساب في القائمة (بالأب الفعلي ParentAccountId).</summary>
    public static Dictionary<Guid, AccountStatementSection> Resolve(IReadOnlyCollection<Account> accounts)
    {
        var byId = accounts.ToDictionary(a => a.Id);
        var result = new Dictionary<Guid, AccountStatementSection>(accounts.Count);
        foreach (var a in accounts)
        {
            AccountStatementSection? found = null;
            var seen = new HashSet<Guid>();
            for (var c = a; c != null && seen.Add(c.Id); c = c.ParentAccountId is { } p ? byId.GetValueOrDefault(p) : null)
                if (c.StatementSection is { } s) { found = s; break; }
            result[a.Id] = found is { } section && Fits(section, a.Type) ? section : DefaultFor(a.Type);
        }
        return result;
    }

    /// <summary>هل التصنيف من جنس نوع الحساب (أصل/التزام/حقوق/إيراد/مصروف).</summary>
    public static bool Fits(AccountStatementSection section, AccountCategory type) => type switch
    {
        AccountCategory.Asset => section is AccountStatementSection.CurrentAsset or AccountStatementSection.NonCurrentAsset,
        AccountCategory.Liability => section is AccountStatementSection.CurrentLiability or AccountStatementSection.NonCurrentLiability,
        AccountCategory.Equity => section == AccountStatementSection.Equity,
        AccountCategory.Revenue => section == AccountStatementSection.Revenue,
        _ => section is AccountStatementSection.CostOfSales or AccountStatementSection.OperatingExpense or AccountStatementSection.OtherExpense,
    };
}
