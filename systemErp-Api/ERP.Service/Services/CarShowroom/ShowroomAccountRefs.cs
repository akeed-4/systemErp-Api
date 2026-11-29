using System.Reflection;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;

namespace ERP.Service.Services.CarShowroom;

/// <summary>
/// حسابات إعدادات المعرض بمعرّفاتها الثابتة (docs/accountid-migration، المرحلة 4ب): كل مرجع من الإعداد نفسه (الرمز للعرض، والمعرّف المرجع)،
/// فلا يصل المحرك سطر بالرمز وحده. الإعداد غير المحفوظ (الافتراضي) يأخذ معرّف حسابه من ربط حساب النظام (<see cref="BindDefaultsAsync"/>).
/// </summary>
internal static class ShowroomAccountRefs
{
    private static readonly (PropertyInfo Code, PropertyInfo Id)[] Accounts = AccountReferences.All
        .Where(r => r.Entity == typeof(CarShowroomSettings))
        .Select(r => (typeof(CarShowroomSettings).GetProperty(r.CodeProperty)!, typeof(CarShowroomSettings).GetProperty(r.IdProperty)!))
        .ToArray();

    /// <summary>
    /// يكمّل معرّف كل حساب في الإعداد بلا معرّف ورمزه رمز حساب نظام افتراضي (إعداد لم يُحفظ بعد): المعرّف من ربط <c>System.{الرمز}</c>
    /// والرمز الحالي للحساب المربوط، فيتبع نقله وإعادة ترقيمه. الحساب المحدد في الإعداد (بمعرّفه) لا يُمس. لا يحفظ.
    /// </summary>
    public static async Task<CarShowroomSettings> BindDefaultsAsync(this CarShowroomSettings s, ErpDbContext db, CancellationToken ct)
    {
        if (Accounts.All(a => a.Id.GetValue(s) != null)) return s;
        var ids = await SystemAccounts.IdMapAsync(db, ct);
        var codes = await SystemAccounts.MapAsync(db, ct);
        foreach (var (code, id) in Accounts)
            if (id.GetValue(s) == null && code.GetValue(s) is string c && ids.TryGetValue(c, out var bound))
            {
                id.SetValue(s, bound);
                code.SetValue(s, codes.GetValueOrDefault(c) ?? c);
            }
        return s;
    }

    public static AccountRef VehicleInventoryAccountRef(this CarShowroomSettings s) => new(s.VehicleInventoryAccount, s.VehicleInventoryAccountId);
    public static AccountRef VehiclesInTransitAccountRef(this CarShowroomSettings s) => new(s.VehiclesInTransitAccount, s.VehiclesInTransitAccountId);
    public static AccountRef CarSalesRevenueAccountRef(this CarShowroomSettings s) => new(s.CarSalesRevenueAccount, s.CarSalesRevenueAccountId);
    public static AccountRef CarCogsAccountRef(this CarShowroomSettings s) => new(s.CarCogsAccount, s.CarCogsAccountId);
    public static AccountRef AccruedChargesAccountRef(this CarShowroomSettings s) => new(s.AccruedChargesAccount, s.AccruedChargesAccountId);
    public static AccountRef TammWalletAccountRef(this CarShowroomSettings s) => new(s.TammWalletAccount, s.TammWalletAccountId);
    public static AccountRef CustomerRechargeAccountRef(this CarShowroomSettings s) => new(s.CustomerRechargeAccount, s.CustomerRechargeAccountId);
    public static AccountRef AddOnRevenueAccountRef(this CarShowroomSettings s) => new(s.AddOnRevenueAccount, s.AddOnRevenueAccountId);
    public static AccountRef AddOnCostAccountRef(this CarShowroomSettings s) => new(s.AddOnCostAccount, s.AddOnCostAccountId);
    public static AccountRef VehicleExpenseAccountRef(this CarShowroomSettings s) => new(s.VehicleExpenseAccount, s.VehicleExpenseAccountId);
    public static AccountRef CustomerDepositsAccountRef(this CarShowroomSettings s) => new(s.CustomerDepositsAccount, s.CustomerDepositsAccountId);
    public static AccountRef PrepaidExpensesAccountRef(this CarShowroomSettings s) => new(s.PrepaidExpensesAccount, s.PrepaidExpensesAccountId);
    public static AccountRef PurchaseCancellationLossAccountRef(this CarShowroomSettings s) => new(s.PurchaseCancellationLossAccount, s.PurchaseCancellationLossAccountId);
    public static AccountRef SupplierClaimsAccountRef(this CarShowroomSettings s) => new(s.SupplierClaimsAccount, s.SupplierClaimsAccountId);
    public static AccountRef ForfeitedDepositsAccountRef(this CarShowroomSettings s) => new(s.ForfeitedDepositsAccount, s.ForfeitedDepositsAccountId);
    public static AccountRef ImportCostsClearingAccountRef(this CarShowroomSettings s) => new(s.ImportCostsClearingAccount, s.ImportCostsClearingAccountId);
}
