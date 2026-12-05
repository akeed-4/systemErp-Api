using System.Globalization;
using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

/// <summary>
/// لوحة العنوان الوطني لمدير المنصة (الحماية بـ RequirePlatformAdmin في الـ API): الإعداد والموافقة الكتابية والحدود والاستهلاك الشهري
/// والإجمالي لكل منشأة. القاعدة المشتركة وحدها؛ لا تُقرأ بيانات أعمال أي منشأة، ولا يُعاد مفتاح الـ API أبداً.
/// </summary>
public class PlatformNationalAddressService : IPlatformNationalAddressService
{
    private const int MaxQuota = 100_000;
    private readonly NationalAddressEngine _engine;
    private readonly ICurrentUser _user;

    public PlatformNationalAddressService(NationalAddressEngine engine, ICurrentUser user) { _engine = engine; _user = user; }

    public async Task<NationalAddressPlatformOverviewDto> OverviewAsync(CancellationToken ct = default)
    {
        await using var catalog = _engine.OpenCatalog();
        var platform = await NationalAddressEngine.PlatformSettingsAsync(catalog, track: false, ct);
        var today = NationalAddressEngine.Today;
        var monthFrom = NationalAddressEngine.MonthStart(today);
        var usage = catalog.Set<NationalAddressUsageDay>().AsNoTracking();

        var inMonth = usage.Where(u => u.Day >= monthFrom);
        var month = new
        {
            Requests = await inMonth.SumAsync(u => (int?)u.Requests, ct) ?? 0, CacheHits = await inMonth.SumAsync(u => (int?)u.CacheHits, ct) ?? 0,
            Failures = await inMonth.SumAsync(u => (int?)u.Failures, ct) ?? 0, Rejected = await inMonth.SumAsync(u => (int?)u.Rejected, ct) ?? 0,
        };
        var yearFrom = NationalAddressEngine.MonthStart(today).AddMonths(-11);
        var byMonth = await usage.Where(u => u.Day >= yearFrom).GroupBy(u => new { u.Day.Year, u.Day.Month }).Select(g => new
        {
            g.Key.Year, g.Key.Month, Requests = g.Sum(u => u.Requests), CacheHits = g.Sum(u => u.CacheHits),
            Failures = g.Sum(u => u.Failures), Rejected = g.Sum(u => u.Rejected),
        }).ToListAsync(ct);
        var months = byMonth.OrderBy(m => m.Year).ThenBy(m => m.Month).Select(m => new NationalAddressMonthPointDto
        {
            Month = $"{m.Year:0000}-{m.Month:00}", Requests = m.Requests, CacheHits = m.CacheHits, Failures = m.Failures, Rejected = m.Rejected,
        }).ToList();

        var rows = await TenantsAsync(null, ct);
        var options = _engine.Options;
        return new NationalAddressPlatformOverviewDto
        {
            Configured = options.Configured, Host = options.Host,
            Enabled = platform.Enabled, CommercialApprovalConfirmed = platform.CommercialApprovalConfirmed,
            ApprovalReference = platform.ApprovalReference, ApprovalDate = platform.ApprovalDate, ApprovalNotes = platform.ApprovalNotes,
            DefaultMonthlyQuota = platform.DefaultMonthlyQuota, AlertThresholdPercent = platform.AlertThresholdPercent,
            MaxPerMinute = options.Spl.MaxPerMinute, MaxPerWeek = options.Spl.MaxPerWeek, CacheHours = options.CacheHours,
            UpdatedAt = platform.UpdatedAt, UpdatedByName = platform.UpdatedByName,
            RequestsLast7Days = await usage.Where(u => u.Day >= today.AddDays(-6)).SumAsync(u => (int?)u.Requests, ct) ?? 0,
            RequestsThisMonth = month.Requests, CacheHitsThisMonth = month.CacheHits,
            FailuresThisMonth = month.Failures, RejectedThisMonth = month.Rejected,
            RequestsTotal = await usage.SumAsync(u => (int?)u.Requests, ct) ?? 0,
            TenantsEnabled = rows.Count(r => r.Enabled && !r.Suspended),
            TenantsNearLimit = rows.Count(r => r.Alert == "near"), TenantsAtLimit = rows.Count(r => r.Alert == "reached"),
            BreakerOpen = _engine.Gate.OpenUntil != null, BreakerUntil = _engine.Gate.OpenUntil,
            LastError = _engine.Gate.LastError, LastErrorAt = _engine.Gate.LastErrorAt,
            Months = months,
        };
    }

    public async Task<NationalAddressPlatformOverviewDto> UpdateSettingsAsync(NationalAddressPlatformSettingsRequestDto r, CancellationToken ct = default)
    {
        if (r.DefaultMonthlyQuota is < 0 or > MaxQuota) throw new ValidationFailedException(Messages.NationalAddressQuotaInvalid);
        if (r.AlertThresholdPercent is < 1 or > 100) throw new ValidationFailedException(Messages.NationalAddressAlertThresholdInvalid);
        var reference = NationalAddressLinks.Clean(r.ApprovalReference);
        // التشغيل التجاري للمنشآت مشروط بموافقة سبل الكتابية بمرجعها
        if (r.CommercialApprovalConfirmed && reference == null) throw new ValidationFailedException(Messages.NationalAddressApprovalReferenceRequired);
        await using (var catalog = _engine.OpenCatalog())
        {
            var row = await NationalAddressEngine.PlatformSettingsAsync(catalog, track: true, ct);
            row.Enabled = r.Enabled;
            row.CommercialApprovalConfirmed = r.CommercialApprovalConfirmed;
            row.ApprovalReference = Clip(reference, 200);
            row.ApprovalDate = r.ApprovalDate?.Date;
            row.ApprovalNotes = Clip(NationalAddressLinks.Clean(r.ApprovalNotes), 1000);
            row.DefaultMonthlyQuota = r.DefaultMonthlyQuota;
            row.AlertThresholdPercent = r.AlertThresholdPercent;
            row.UpdatedAt = DateTime.UtcNow;
            row.UpdatedByName = Clip(_user.Name ?? _user.Email, 256);
            await catalog.SaveChangesAsync(ct);
        }
        return await OverviewAsync(ct);
    }

    public async Task<List<NationalAddressTenantUsageRowDto>> TenantsAsync(string? month, CancellationToken ct = default)
    {
        var today = NationalAddressEngine.Today;
        var from = NationalAddressEngine.MonthStart(today);
        if (!string.IsNullOrWhiteSpace(month))
        {
            if (!DateTime.TryParseExact(month.Trim(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var picked))
                throw new ValidationFailedException(Messages.NationalAddressMonthInvalid);
            from = picked;
        }
        var to = from.AddMonths(1);

        await using var catalog = _engine.OpenCatalog();
        var platform = await NationalAddressEngine.PlatformSettingsAsync(catalog, track: false, ct);
        var settings = await catalog.Set<NationalAddressTenantSettings>().AsNoTracking().ToDictionaryAsync(s => s.TenantId, ct);
        var usage = catalog.Set<NationalAddressUsageDay>().AsNoTracking();
        var inMonth = await usage.Where(u => u.Day >= from && u.Day < to).GroupBy(u => u.TenantId).Select(g => new
        {
            TenantId = g.Key, Requests = g.Sum(u => u.Requests), CacheHits = g.Sum(u => u.CacheHits),
            Failures = g.Sum(u => u.Failures), Rejected = g.Sum(u => u.Rejected),
        }).ToDictionaryAsync(x => x.TenantId, ct);
        var totals = await usage.GroupBy(u => u.TenantId).Select(g => new { TenantId = g.Key, Total = g.Sum(u => u.Requests), Last = g.Max(u => u.LastAt) })
            .ToDictionaryAsync(x => x.TenantId, ct);

        // المنشآت التي فعّلت الخدمة أو استعملتها (والمنصة نفسها لاختبارات المدير)
        var ids = settings.Keys.Concat(totals.Keys).Distinct().ToList();
        var names = await catalog.Set<Tenant>().IgnoreQueryFilters().AsNoTracking().Where(t => ids.Contains(t.Id))
            .Select(t => new { t.Id, t.NameAr }).ToDictionaryAsync(t => t.Id, t => t.NameAr, ct);
        var threshold = Math.Clamp(platform.AlertThresholdPercent, 1, 100);
        return ids.Select(id =>
        {
            settings.TryGetValue(id, out var s);
            inMonth.TryGetValue(id, out var m);
            totals.TryGetValue(id, out var t);
            var quota = s?.MonthlyQuota ?? platform.DefaultMonthlyQuota;
            var used = m?.Requests ?? 0;
            var percent = quota > 0 ? (int)Math.Min(999, Math.Round(used * 100m / quota)) : (used > 0 ? 100 : 0);
            return new NationalAddressTenantUsageRowDto
            {
                TenantId = id, TenantName = id == Guid.Empty ? Messages.NationalAddressPlatformTests : names.GetValueOrDefault(id) ?? id.ToString(),
                Enabled = s?.Enabled == true, Suspended = s?.Suspended == true, CustomQuota = s?.MonthlyQuota, MonthlyQuota = quota,
                UsedThisMonth = used, CacheHitsThisMonth = m?.CacheHits ?? 0, FailuresThisMonth = m?.Failures ?? 0, RejectedThisMonth = m?.Rejected ?? 0,
                TotalRequests = t?.Total ?? 0, LastRequestAt = t?.Last, UsagePercent = percent,
                Alert = id == Guid.Empty ? "none" : used >= quota ? "reached" : percent >= threshold ? "near" : "none",
            };
        }).OrderByDescending(r => r.UsagePercent).ThenBy(r => r.TenantName).ToList();
    }

    public async Task<NationalAddressTenantUsageRowDto> UpdateTenantAsync(Guid tenantId, NationalAddressTenantQuotaRequestDto r, CancellationToken ct = default)
    {
        if (r.MonthlyQuota is < 0 or > MaxQuota) throw new ValidationFailedException(Messages.NationalAddressQuotaInvalid);
        await using (var catalog = _engine.OpenCatalog())
        {
            if (tenantId == Guid.Empty || !await catalog.Set<Tenant>().IgnoreQueryFilters().AnyAsync(t => t.Id == tenantId, ct))
                throw new NotFoundException(Messages.CompanyNotFound);
            var row = await catalog.Set<NationalAddressTenantSettings>().FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);
            if (row == null) catalog.Add(row = new NationalAddressTenantSettings { TenantId = tenantId });
            row.MonthlyQuota = r.MonthlyQuota;
            row.Suspended = r.Suspended;
            row.UpdatedAt = DateTime.UtcNow;
            await catalog.SaveChangesAsync(ct);
        }
        return (await TenantsAsync(null, ct)).First(x => x.TenantId == tenantId);
    }

    public async Task<NationalAddressResultDto> TestAsync(NationalAddressVerifyRequestDto r, CancellationToken ct = default)
    {
        var (b, p, a) = (NationalAddressLinks.Clean(r.BuildingNo), NationalAddressLinks.Clean(r.PostalCode), NationalAddressLinks.Clean(r.AdditionalNo));
        if (b == null || p == null || a == null || !NationalAddressLinks.IsValidSaudiNumbers(b, p, a))
            throw new ValidationFailedException(Messages.NationalAddressVerifyNeedsNumbers);
        // الاختبار يتجاوز التخزين المؤقت ليقيس الاتصال فعلاً
        return await _engine.RunAsync($"test|{Guid.NewGuid():N}", token => _engine.Provider.VerifyAsync(b, p, a, token), verify: true, ct, platformTest: true);
    }

    private static string? Clip(string? v, int max) => v == null ? null : v.Length <= max ? v : v[..max];
}
