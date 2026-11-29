using ERP.Service.Data;
using ERP.Service.Services.CarShowroom;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// صلاحية حساب لدور ترحيل (من إعدادات الحسابات أو حساب مخزون موقع): موجود، فرعي، ليس حساب طرف ولا نقدية/بنك ولا حساباً
/// من إعدادات معرض السيارات، ونوعه يناسب الدور.
/// </summary>
internal static class AccountRoleRules
{
    /// <summary>رسائل المخالفات لكل (دور، حساب)؛ فارغة إن صلحت كلها.</summary>
    public static async Task<List<string>> ProblemsAsync(ErpDbContext db, IEnumerable<(PostingAccounts.Role Role, string Code)> assignments, CancellationToken ct)
    {
        var chart = await db.Set<Account>().AsNoTracking()
            .Select(a => new { a.Code, a.ParentCode, a.Type, a.LinkedEntityType, a.IsSystem }).ToDictionaryAsync(a => a.Code, ct);
        var parents = chart.Values.Select(a => a.ParentCode).OfType<string>().ToHashSet();
        // جذور النقدية: الصناديق، والبنوك إن كانت مجموعة النظام (حساب المستخدم بالرمز 110 ليس نقدية)
        var treasuryRoots = TreasuryAccounts.Roots(db, c => chart.TryGetValue(c, out var a) ? a.IsSystem : null);
        bool IsUnder(string code, string root)
        {
            for (var c = code; c != null; c = chart.TryGetValue(c, out var a) ? a.ParentCode : null)
                if (c == root) return true;
            return false;
        }
        var showroom = await ShowroomAccountsAsync(db, ct);

        var errors = new List<string>();
        foreach (var (role, code) in assignments)
        {
            if (!chart.TryGetValue(code, out var account)) errors.Add(string.Format(Messages.AccountSettingNotFound, role.Label, code));
            else if (parents.Contains(code)) errors.Add(string.Format(Messages.AccountSettingIsParent, role.Label, code));
            // حساب الموقع المرتبط به حساب مخزون عادي؛ حسابات العملاء والموردين والبنوك لا تصلح لدور
            else if (account.LinkedEntityType is { } linked && linked != LinkedEntityType.Warehouse) errors.Add(string.Format(Messages.AccountSettingIsPartyAccount, role.Label, code));
            else if (treasuryRoots.Any(root => IsUnder(code, root))) errors.Add(string.Format(Messages.AccountSettingIsCashOrBank, role.Label, code));
            else if (showroom.Contains(code)) errors.Add(string.Format(Messages.AccountSettingIsShowroomAccount, role.Label, code));
            else if (!role.Types.Contains(account.Type)) errors.Add(string.Format(Messages.AccountSettingWrongType, role.Label, code));
        }
        return errors;
    }

    /// <summary>حسابات المعرض تُقرأ من إعداداته (كل خاصية حساب فيها) فلا تُخلط بها حسابات البضاعة العامة ولا أدوار الترحيل.</summary>
    public static async Task<HashSet<string>> ShowroomAccountsAsync(ErpDbContext db, CancellationToken ct)
    {
        var car = await SalesCharges.SettingsAsync(db, ct);
        return typeof(CarShowroomSettings).GetProperties()
            .Where(p => p.PropertyType == typeof(string) && p.Name.EndsWith("Account"))
            .Select(p => p.GetValue(car) as string).OfType<string>().ToHashSet();
    }
}
