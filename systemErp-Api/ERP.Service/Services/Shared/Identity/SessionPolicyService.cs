using System.Collections.Concurrent;
using System.Security.Claims;
using ERP.Core.Contracts.Shared;
using ERP.Service.Data;
using Microsoft.AspNetCore.Http;

namespace ERP.Service.Services.Shared;

/// <summary>
/// الجلسة الواحدة: السياسة الفعلية لكل منشأة محفوظة في الذاكرة لدقيقة (فلا استعلام إضافي على الطلبات والسياسة معطلة)،
/// وحين تُفعَّل يُقرأ معرّف الجلسة النشطة بمفتاح المستخدم الأساسي مع كل طلب، فيُرفض الرمز القديم فور دخول جهاز آخر.
/// </summary>
public class SessionPolicyService : ISessionPolicyService
{
    private static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(1);
    private static readonly ConcurrentDictionary<Guid, (bool Enabled, DateTime Until)> Cache = new();

    private readonly ErpDbContext _db;
    private readonly ICurrentUser _user;
    private readonly ITenantContext _tenant;
    private readonly IHttpContextAccessor _http;

    public SessionPolicyService(ErpDbContext db, ICurrentUser user, ITenantContext tenant, IHttpContextAccessor http)
    {
        _db = db; _user = user; _tenant = tenant; _http = http;
    }

    public async Task<bool> IsSingleSessionEnabledAsync(Guid tenantId, CancellationToken ct = default)
    {
        if (Cache.TryGetValue(tenantId, out var cached) && cached.Until > DateTime.UtcNow) return cached.Enabled;
        var choice = await _db.Set<Tenant>().AsNoTracking().IgnoreQueryFilters().Where(t => t.Id == tenantId)
            .Select(t => t.SingleSessionPerUser).FirstOrDefaultAsync(ct);
        var (platformDefault, tenantMayOverride) = await PlatformPolicyAsync(_db, ct);
        var enabled = Effective(choice, platformDefault, tenantMayOverride);
        Cache[tenantId] = (enabled, DateTime.UtcNow.Add(CacheFor));
        return enabled;
    }

    /// <summary>سياسة المنصة من PlatformSetting (القاعدة المشتركة): الغياب = معطلة افتراضياً ومسموح للمنشأة تغييرها.</summary>
    internal static async Task<(bool Default, bool TenantMayOverride)> PlatformPolicyAsync(ErpDbContext db, CancellationToken ct)
    {
        var rows = await db.Catalog.Set<PlatformSetting>().AsNoTracking()
            .Where(s => s.Key == PlatformSetting.SingleSessionDefault || s.Key == PlatformSetting.SingleSessionTenantOverride)
            .ToDictionaryAsync(s => s.Key, s => s.Value, ct);
        bool Read(string key, bool fallback) => rows.TryGetValue(key, out var v) && bool.TryParse(v, out var b) ? b : fallback;
        return (Read(PlatformSetting.SingleSessionDefault, false), Read(PlatformSetting.SingleSessionTenantOverride, true));
    }

    internal static bool Effective(bool? tenantChoice, bool platformDefault, bool tenantMayOverride)
        => tenantMayOverride && tenantChoice is bool choice ? choice : platformDefault;

    public async Task<bool> IsCurrentSessionValidAsync(CancellationToken ct = default)
    {
        if (!_user.IsAuthenticated || _user.UserId is not { } userId || _tenant.TenantId is not { } tenantId) return true;
        if (!await IsSingleSessionEnabledAsync(tenantId, ct)) return true;
        // رمز بلا sid (صدر قبل هذه الميزة) أو بمعرّف غير صالح لا يُقبل مع السياسة المفعّلة
        if (!Guid.TryParse(_http.HttpContext?.User.FindFirstValue(CurrentUser.SessionClaim), out var sessionId)) return false;
        var active = await _db.Set<User>().AsNoTracking().IgnoreQueryFilters().Where(u => u.Id == userId)
            .Select(u => u.ActiveSessionId).FirstOrDefaultAsync(ct);
        return active == sessionId;
    }

    public async Task EndCurrentSessionAsync(CancellationToken ct = default)
    {
        if (_user.UserId is not { } userId
            || !Guid.TryParse(_http.HttpContext?.User.FindFirstValue(CurrentUser.SessionClaim), out var sessionId)) return;
        // شرط المعرّف داخل التحديث نفسه: لا يمحو جلسة أحدث بدأت على جهاز آخر
        await _db.Set<User>().IgnoreQueryFilters().Where(u => u.Id == userId && u.ActiveSessionId == sessionId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ActiveSessionId, (Guid?)null), ct);
    }

    public void Invalidate(Guid? tenantId = null)
    {
        if (tenantId is { } id) Cache.TryRemove(id, out _);
        else Cache.Clear();
    }
}
