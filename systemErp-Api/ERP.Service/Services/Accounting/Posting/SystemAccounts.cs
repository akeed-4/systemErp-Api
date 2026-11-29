using System.Runtime.CompilerServices;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// حسابات النظام بمعرّفها الثابت (docs/accountid-migration، المرحلة 4): كل حساب في الشجرة الافتراضية (<see cref="DefaultAccounts.Chart"/>) مربوط
/// بمفتاح وظيفي ثابت <c>System.{الرمز الافتراضي}</c> في <see cref="AccountBinding"/> (معرّف الحساب، لا رقمه). الرمز الافتراضي اسم المفتاح فقط؛
/// الخدمات تسأل عن الرمز الحالي للحساب المربوط فتبقى صحيحة بعد نقله أو إعادة ترقيمه. بلا ربط (منشأة لم تُربط بعد) يبقى الرمز الافتراضي كما كان.
/// الخريطة تُحمَّل مرة لكل سياق قاعدة (طلب) باستعلام واحد.
/// </summary>
public static class SystemAccounts
{
    public const string KeyPrefix = "System.";

    private static readonly HashSet<string> SeedCodes = DefaultAccounts.Chart.Select(a => a.Code).ToHashSet();
    private static readonly ConditionalWeakTable<ErpDbContext, Dictionary<string, string>> Maps = new();

    public static string KeyOf(string defaultCode) => KeyPrefix + defaultCode;

    public static bool IsSystemKey(string semanticKey) => semanticKey.StartsWith(KeyPrefix, StringComparison.Ordinal);

    /// <summary>الرمز الحالي لحساب النظام الذي رمزه الافتراضي <paramref name="defaultCode"/>.</summary>
    public static async Task<string> CodeAsync(ErpDbContext db, string defaultCode, CancellationToken ct = default)
        => (await MapAsync(db, ct)).GetValueOrDefault(defaultCode) ?? defaultCode;

    /// <summary>
    /// الرمز الحالي لحساب النظام (نسخة متزامنة للمسارات التي لا تمرّر رمز إلغاء): الخريطة تُحمَّل مرة لكل سياق ثم تُقرأ من الذاكرة.
    /// </summary>
    public static string Code(ErpDbContext db, string defaultCode)
    {
        if (!Maps.TryGetValue(db, out var map)) map = MapAsync(db).GetAwaiter().GetResult();
        return map.GetValueOrDefault(defaultCode) ?? defaultCode;
    }

    /// <summary>الخريطة (الرمز الافتراضي ← الحالي) متزامنة: تُحمَّل مرة لكل سياق.</summary>
    public static IReadOnlyDictionary<string, string> Map(ErpDbContext db)
        => Maps.TryGetValue(db, out var map) ? map : MapAsync(db).GetAwaiter().GetResult();

    /// <summary>الرموز الحالية لعدة حسابات نظام (بترتيبها).</summary>
    public static async Task<string[]> CodesAsync(ErpDbContext db, CancellationToken ct, params string[] defaultCodes)
    {
        var map = await MapAsync(db, ct);
        return defaultCodes.Select(c => map.GetValueOrDefault(c) ?? c).ToArray();
    }

    /// <summary>الرمز الافتراضي ← الرمز الحالي لكل حساب نظام مربوط.</summary>
    public static async Task<Dictionary<string, string>> MapAsync(ErpDbContext db, CancellationToken ct = default)
    {
        if (Maps.TryGetValue(db, out var cached)) return cached;
        var bound = await (from b in db.Set<AccountBinding>().AsNoTracking()
                           join a in db.Set<Account>().AsNoTracking() on b.AccountId equals a.Id
                           where b.SemanticKey.StartsWith(KeyPrefix)
                           select new { b.SemanticKey, a.Code, a.Id }).ToListAsync(ct);
        var map = bound.ToDictionary(b => b.SemanticKey[KeyPrefix.Length..], b => b.Code);
        Maps.AddOrUpdate(db, map);
        IdMaps.AddOrUpdate(db, bound.ToDictionary(b => b.SemanticKey[KeyPrefix.Length..], b => b.Id));
        return map;
    }

    private static readonly ConditionalWeakTable<ErpDbContext, Dictionary<string, Guid>> IdMaps = new();

    /// <summary>الرمز الافتراضي ← معرّف حساب النظام المربوط (من AccountBinding مباشرة، لا بالبحث بالرمز).</summary>
    public static async Task<Dictionary<string, Guid>> IdMapAsync(ErpDbContext db, CancellationToken ct = default)
    {
        if (IdMaps.TryGetValue(db, out var ids)) return ids;
        await MapAsync(db, ct);
        return IdMaps.TryGetValue(db, out ids) ? ids : new();
    }

    /// <summary>مرجع حساب النظام: معرّفه من الربط ورمزه الحالي؛ غير المربوط يبقى بالرمز الافتراضي (يحله المحرك).</summary>
    public static async Task<AccountRef> RefAsync(ErpDbContext db, string defaultCode, CancellationToken ct = default)
    {
        var code = await CodeAsync(db, defaultCode, ct);
        var ids = await IdMapAsync(db, ct);
        return new AccountRef(code, ids.TryGetValue(defaultCode, out var id) ? id : null);
    }

    /// <summary>نسخة متزامنة من <see cref="RefAsync"/> (الخريطة تُحمَّل مرة لكل سياق).</summary>
    public static AccountRef Ref(ErpDbContext db, string defaultCode) => RefAsync(db, defaultCode).GetAwaiter().GetResult();

    /// <summary>يُسقط الخريطة المحمَّلة للسياق (بعد ربط أو نقل أو إعادة ترقيم في الطلب نفسه).</summary>
    public static void Invalidate(ErpDbContext db)
    {
        Maps.Remove(db);
        IdMaps.Remove(db);
    }

    /// <summary>
    /// يربط كل حساب نظام غير مربوط بالحساب الذي يحمل رمزه الافتراضي الآن (إن وُجد). يُستدعى قبل أي نقل أو إعادة ترقيم وفي فحص السلامة،
    /// فلا يُفقد ربط حساب نظام بعد تغيّر رقمه. لا يحفظ؛ يضيف الربط للسياق ويعيد عدده.
    /// </summary>
    public static async Task<int> BindMissingAsync(ErpDbContext db, CancellationToken ct = default)
    {
        var keys = SeedCodes.Select(KeyOf).ToList();
        var boundKeys = (await db.Set<AccountBinding>().Where(b => keys.Contains(b.SemanticKey)).Select(b => b.SemanticKey).ToListAsync(ct))
            .Concat(db.ChangeTracker.Entries<AccountBinding>().Where(e => e.State == EntityState.Added).Select(e => e.Entity.SemanticKey))
            .ToHashSet();
        var unbound = SeedCodes.Where(c => !boundKeys.Contains(KeyOf(c))).ToList();
        if (unbound.Count == 0) return 0;
        var accounts = await db.Set<Account>().Where(a => unbound.Contains(a.Code)).Select(a => new { a.Id, a.Code }).ToListAsync(ct);
        foreach (var a in accounts) db.Add(new AccountBinding { SemanticKey = KeyOf(a.Code), AccountId = a.Id });
        if (accounts.Count > 0) Invalidate(db);
        return accounts.Count;
    }

    /// <summary>
    /// حساب نظام قائم سيتغير رمزه من <paramref name="oldCode"/>: إن كان رمزه الافتراضي ولم يُربط بعد يُربط بمعرّفه أولاً
    /// فيتبعه المفتاح بعد التغيير (يستدعيه اتساق الحفظ عند إعادة الترقيم).
    /// </summary>
    internal static async Task BindBeforeRenameAsync(ErpDbContext db, Account account, string oldCode, CancellationToken ct)
    {
        if (!SeedCodes.Contains(oldCode)) return;
        var key = KeyOf(oldCode);
        if (db.ChangeTracker.Entries<AccountBinding>().Any(e => e.Entity.SemanticKey == key && e.State != EntityState.Deleted)) return;
        if (await db.Set<AccountBinding>().IgnoreQueryFilters().AnyAsync(b => b.TenantId == account.TenantId && b.SemanticKey == key, ct)) return;
        db.Add(new AccountBinding { TenantId = account.TenantId, CreatedAt = DateTime.UtcNow, SemanticKey = key, AccountId = account.Id });
        Invalidate(db);
        AccountKeyResolver.Invalidate(account.TenantId);
    }
}
