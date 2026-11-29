using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.CarShowroom;

/// <summary>
/// مخزون السيارات في حساب موقعها. كل مسارات التكلفة القائمة (الشراء، أمر الاستيراد، التكاليف المحمّلة، الاستلام، الإلغاء، الجرد) تبقى على
/// مخزون السيارات العام (1142) كحساب تجميع، ثم تُزامَن كل سيارة:
/// <list type="bullet">
/// <item>المتاحة أو المحجوزة في موقع له حساباته الخاصة: تكلفتها الكاملة في مخزون الموقع (مدين الموقع / دائن 1142 بالفرق).</item>
/// <item>غيرها (مسودة، في الطريق، ملغاة، مشطوبة): لا شيء في الموقع (ما حُجز يعود لـ 1142).</item>
/// <item>المباعة لا تُزامَن: البيع يخصمها من حساب موقعها مباشرة (<see cref="TakeForSaleAsync"/>)، ومرتجعه يعيدها إليه.</item>
/// </list>
/// القيد مجمَّع لكل استدعاء بمصدر <c>car_site_inventory</c>. الموقع الرئيسي بلا حسابات خاصة فتبقى سياراته في 1142.
/// </summary>
internal static class VehicleSiteLedger
{
    public const string SourceType = "car_site_inventory";

    /// <summary>حساب مخزون كل موقع له حساباته الخاصة (المبيعات والمخزون).</summary>
    public static async Task<Dictionary<Guid, string>> SiteAccountsAsync(ErpDbContext db, CancellationToken ct)
        => (await SiteAccountRefsAsync(db, ct)).ToDictionary(x => x.Key, x => x.Value.Code);

    /// <summary>حساب مخزون كل موقع له حساباته الخاصة بمعرّفه من الموقع.</summary>
    private static async Task<Dictionary<Guid, AccountRef>> SiteAccountRefsAsync(ErpDbContext db, CancellationToken ct)
        => (await db.Set<Warehouse>().AsNoTracking().Where(w => w.SalesAccountCode != null && w.InventoryAccountCode != null)
                .Select(w => new { w.Id, w.InventoryAccountCode, w.InventoryAccountId }).ToListAsync(ct))
            .ToDictionary(w => w.Id, w => new AccountRef(w.InventoryAccountCode!, w.InventoryAccountId));

    private static AccountRef? BookedOf(Vehicle v) => AccountRef.Of(v.SiteInventoryAccountCode, v.SiteInventoryAccountId);

    private static void Book(Vehicle v, AccountRef? account, decimal cost)
    {
        (v.SiteInventoryAccountCode, v.SiteInventoryAccountId) = (account?.Code, account?.Id);
        v.SiteBookedCost = cost;
    }

    /// <summary>يزامن السيارات المحددة مع حساب موقعها ويرحّل الفرق في قيد واحد. يحفظ التغييرات.</summary>
    public static async Task SyncAsync(ErpDbContext db, IAccountingPostingService posting, IEnumerable<Guid> vehicleIds, string reason, CancellationToken ct)
    {
        var ids = vehicleIds.Distinct().ToList();
        if (ids.Count == 0) return;
        var vehicles = await db.Set<Vehicle>().Where(v => ids.Contains(v.Id) && v.Status != VehicleStatus.Sold).ToListAsync(ct);
        if (vehicles.Count == 0) return;
        var sites = await SiteAccountRefsAsync(db, ct);
        var pool = (await SalesCharges.SettingsAsync(db, ct)).VehicleInventoryAccountRef();
        var net = new Dictionary<AccountRef, decimal>();
        void Move(AccountRef account, decimal amount) => net[account] = net.GetValueOrDefault(account) + amount;

        foreach (var v in vehicles)
        {
            var inStock = InventoryCountLines.InStock.Contains(v.Status);
            AccountRef? target = inStock && v.WarehouseId is Guid w && sites.TryGetValue(w, out var site) ? site : null;
            var amount = target == null ? 0m : DocumentPricing.Round(v.TotalCost);
            var booked = BookedOf(v);
            var same = target is { } t ? booked is { } b && t.SameAs(b) : booked == null;
            if (same && amount == v.SiteBookedCost) continue;
            // ما حُجز سابقاً يعود للتجميع، ثم يُحجز الجديد في موقعه
            if (booked is { } previous && v.SiteBookedCost != 0) { Move(previous, -v.SiteBookedCost); Move(pool, v.SiteBookedCost); }
            if (target is { } next && amount != 0) { Move(next, amount); Move(pool, -amount); }
            Book(v, target, amount);
        }
        await PostAsync(db, posting, net, reason, ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// البيع: تُزامَن سيارات الفاتورة ثم تخرج من حساب موقعها؛ يُرجع حساب المخزون الذي تُخصم منه (حساب الموقع إن كانت كلها فيه، وإلا
    /// <paramref name="fallback"/> أو 1142). الحجز يُصفَّر لأن قيد البيع يخصمه.
    /// </summary>
    public static async Task<AccountRef?> TakeForSaleAsync(ErpDbContext db, IAccountingPostingService posting, IReadOnlyCollection<Guid> vehicleIds, AccountRef? fallback,
        CancellationToken ct)
    {
        await SyncAsync(db, posting, vehicleIds, "نقل السيارات لمخزون معرضها قبل البيع", ct);
        var vehicles = await db.Set<Vehicle>().Where(v => vehicleIds.Contains(v.Id)).ToListAsync(ct);
        var accounts = vehicles.Select(BookedOf).Distinct().ToList();
        if (accounts.Count != 1 || accounts[0] is not { } site)
        {
            // سيارات من مواقع مختلفة الحساب في فاتورة واحدة (لا يحدث: الفاتورة من معرض واحد): تعود للتجميع وتُخصم منه
            await UnbookAsync(db, posting, vehicles, "إعادة سيارات لمخزون السيارات العام قبل بيعها", ct);
            return fallback;
        }
        foreach (var v in vehicles) Book(v, null, 0);
        return site;
    }

    /// <summary>عودة سيارات إلى المخزون بقيد خصمها/أعاد إليها حساب <paramref name="account"/> (إلغاء البيع أو مرتجعه): يُسجَّل حجزها بلا قيد.</summary>
    public static async Task RestoreAsync(ErpDbContext db, IEnumerable<Vehicle> vehicles, string? account, CancellationToken ct)
    {
        var sites = await SiteAccountRefsAsync(db, ct);
        // الحساب المعطى رمز مستند البيع: يُطابَق بحساب موقع، والمعرّف من الموقع نفسه
        var site = sites.Values.Cast<AccountRef?>().FirstOrDefault(s => string.Equals(s!.Value.Code, account, StringComparison.OrdinalIgnoreCase));
        if (account == null || site == null) return;
        foreach (var v in vehicles) Book(v, site, DocumentPricing.Round(v.TotalCost));
    }

    /// <summary>عودة سيارات مباعة (إلغاء مرتجع البيع): قيد البيع المستعاد يخصمها من حسابها، فيُصفَّر الحجز بلا قيد.</summary>
    public static void Release(IEnumerable<Vehicle> vehicles)
    {
        foreach (var v in vehicles) Book(v, null, 0);
    }

    /// <summary>يعيد ما حُجز للسيارات في مواقعها إلى مخزون السيارات العام (قبل إلغاء شرائها أو حذفها). الحفظ على المستدعي.</summary>
    public static async Task UnbookAsync(ErpDbContext db, IAccountingPostingService posting, List<Vehicle> vehicles, string reason, CancellationToken ct)
    {
        var pool = (await SalesCharges.SettingsAsync(db, ct)).VehicleInventoryAccountRef();
        var net = new Dictionary<AccountRef, decimal>();
        foreach (var v in vehicles.Where(v => BookedOf(v) != null && v.SiteBookedCost != 0))
        {
            var booked = BookedOf(v)!.Value;
            net[booked] = net.GetValueOrDefault(booked) - v.SiteBookedCost;
            net[pool] = net.GetValueOrDefault(pool) + v.SiteBookedCost;
            Book(v, null, 0);
        }
        await PostAsync(db, posting, net, reason, ct);
    }

    private static async Task PostAsync(ErpDbContext db, IAccountingPostingService posting, Dictionary<AccountRef, decimal> net, string reason, CancellationToken ct)
    {
        var lines = net.Where(x => x.Value != 0)
            .Select(x => x.Value > 0 ? new PostingLine(x.Key, x.Value, 0, reason) : new PostingLine(x.Key, 0, -x.Value, reason)).ToList();
        if (lines.Count == 0) return;
        await posting.PostAsync(new GenericPostingRequest
        {
            Date = SaudiTime.Today, Description = reason, SourceType = SourceType, Module = PlatformModules.CarShowroom, Lines = lines,
        }, ct);
    }
}
