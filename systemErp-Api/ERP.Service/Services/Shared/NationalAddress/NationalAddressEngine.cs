using ERP.Service.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERP.Service.Services.Shared;

/// <summary>
/// مسار كل استعلام عنوان وطني: الإتاحة (المفتاح، تشغيل المنصة، موافقة سبل، تفعيل المنشأة، الإيقاف) ← التخزين المؤقت ← الحد الشهري
/// للمنشأة ← حد الأسبوع للمنصة ← القاطع وحد الدقيقة ← سبل ← احتساب الاستهلاك. كل قراءة وكتابة للإعداد والاستهلاك في القاعدة المشتركة
/// بسياق مستقل قصير العمر (لا يختلط بمعاملة المنشأة)، وفشل التسجيل لا يُفشل الاستعلام. الحد الشهري حد مرن (قراءة ثم إرسال).
/// </summary>
public sealed class NationalAddressEngine
{
    private readonly ITenantConnectionResolver _resolver;
    private readonly ITenantContext _tenant;
    private readonly INationalAddressProvider _provider;
    private readonly NationalAddressGate _gate;
    private readonly NationalAddressCache _cache;
    private readonly NationalAddressOptions _options;
    private readonly ILogger<NationalAddressEngine> _log;

    public NationalAddressEngine(ITenantConnectionResolver resolver, ITenantContext tenant, INationalAddressProvider provider, NationalAddressGate gate,
        NationalAddressCache cache, IOptions<NationalAddressOptions> options, ILogger<NationalAddressEngine> log)
    {
        _resolver = resolver; _tenant = tenant; _provider = provider; _gate = gate; _cache = cache; _options = options.Value; _log = log;
    }

    public INationalAddressProvider Provider => _provider;
    public NationalAddressGate Gate => _gate;
    public NationalAddressCache Cache => _cache;
    public NationalAddressOptions Options => _options;

    public ErpDbContext OpenCatalog() => new(_resolver.OptionsFor(_resolver.CatalogConnectionString), _tenant);

    public static DateTime Today => SaudiTime.Today;
    public static DateTime MonthStart(DateTime day) => new(day.Year, day.Month, 1);
    public static int MonthKey(DateTime day) => day.Year * 100 + day.Month;

    /// <summary>إعداد المنصة؛ يُنشأ بالقيم الافتراضية عند أول قراءة (معطّل، بلا موافقة، 100 شهرياً).</summary>
    public static async Task<NationalAddressPlatformSettings> PlatformSettingsAsync(ErpDbContext catalog, bool track, CancellationToken ct)
    {
        var set = catalog.Set<NationalAddressPlatformSettings>();
        var row = track ? await set.FirstOrDefaultAsync(s => s.Id == NationalAddressPlatformSettings.SingletonId, ct)
            : await set.AsNoTracking().FirstOrDefaultAsync(s => s.Id == NationalAddressPlatformSettings.SingletonId, ct);
        if (row != null) return row;
        row = new NationalAddressPlatformSettings();
        set.Add(row);
        try { await catalog.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            catalog.ChangeTracker.Clear(); // أنشأه طلب متزامن
            return await set.AsTracking().FirstAsync(s => s.Id == NationalAddressPlatformSettings.SingletonId, ct);
        }
        return row;
    }

    public sealed record TenantState(NationalAddressPlatformSettings Platform, NationalAddressTenantSettings? Settings, int Quota, int Used, string? DisabledReason);

    public async Task<TenantState> TenantStateAsync(ErpDbContext catalog, Guid tenantId, CancellationToken ct)
    {
        var platform = await PlatformSettingsAsync(catalog, track: false, ct);
        var settings = await catalog.Set<NationalAddressTenantSettings>().AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId, ct);
        var quota = settings?.MonthlyQuota ?? platform.DefaultMonthlyQuota;
        var from = MonthStart(Today);
        var used = await catalog.Set<NationalAddressUsageDay>().AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Day >= from).SumAsync(u => (int?)u.Requests, ct) ?? 0;
        string? reason =
            !_provider.Configured ? NationalAddressDisabledReasons.NotConfigured
            : !platform.Enabled ? NationalAddressDisabledReasons.PlatformDisabled
            : !platform.CommercialApprovalConfirmed ? NationalAddressDisabledReasons.AwaitingApproval
            : settings is not { Enabled: true } ? NationalAddressDisabledReasons.TenantDisabled
            : settings.Suspended ? NationalAddressDisabledReasons.Suspended
            : null;
        return new TenantState(platform, settings, quota, used, reason);
    }

    public static string DisabledMessage(string reason) => reason switch
    {
        NationalAddressDisabledReasons.NotConfigured => Messages.NationalAddressNotConfigured,
        NationalAddressDisabledReasons.PlatformDisabled => Messages.NationalAddressPlatformDisabled,
        NationalAddressDisabledReasons.AwaitingApproval => Messages.NationalAddressAwaitingApproval,
        NationalAddressDisabledReasons.Suspended => Messages.NationalAddressSuspended,
        _ => Messages.NationalAddressTenantDisabled,
    };

    /// <summary>
    /// ينفّذ استعلاماً لمنشأة (أو للمنصة حين <paramref name="platformTest"/>: بلا شرط الموافقة ولا حد المنشأة، ويُحتسب على Guid.Empty).
    /// </summary>
    public async Task<NationalAddressResultDto> RunAsync(string cacheKey, Func<CancellationToken, Task<NationalAddressProviderResult>> call,
        bool verify, CancellationToken ct, bool platformTest = false)
    {
        var tenantId = platformTest ? Guid.Empty : _tenant.TenantId ?? Guid.Empty;
        if (!platformTest && tenantId == Guid.Empty) return Disabled(NationalAddressDisabledReasons.TenantDisabled);

        int quota = 0, used = 0, alertPercent = 80;
        await using (var catalog = OpenCatalog())
        {
            if (platformTest)
            {
                if (!_provider.Configured) return Disabled(NationalAddressDisabledReasons.NotConfigured);
            }
            else
            {
                var state = await TenantStateAsync(catalog, tenantId, ct);
                if (state.DisabledReason is { } reason) return Disabled(reason);
                (quota, used, alertPercent) = (state.Quota, state.Used, state.Platform.AlertThresholdPercent);
            }

            if (_cache.TryGet(cacheKey, out var cached))
            {
                await RecordAsync(tenantId, cacheHits: 1);
                return cached;
            }
            if (!platformTest && used >= quota)
            {
                await RecordAsync(tenantId, rejected: 1);
                return Result(NationalAddressStatuses.QuotaExceeded, string.Format(Messages.NationalAddressQuotaExceeded, quota));
            }
            if (_options.Spl.MaxPerWeek > 0)
            {
                var weekFrom = Today.AddDays(-6);
                var week = await catalog.Set<NationalAddressUsageDay>().AsNoTracking().Where(u => u.Day >= weekFrom)
                    .SumAsync(u => (int?)u.Requests, ct) ?? 0;
                if (week >= _options.Spl.MaxPerWeek)
                {
                    await RecordAsync(tenantId, rejected: 1);
                    return Result(NationalAddressStatuses.Throttled, Messages.NationalAddressBusy);
                }
            }
        }

        if (_gate.OpenUntil != null)
        {
            await RecordAsync(tenantId, rejected: 1);
            return Result(NationalAddressStatuses.Unavailable, Messages.NationalAddressUnavailable);
        }
        if (!_gate.TryAcquire(_options.Spl.MaxPerMinute))
        {
            await RecordAsync(tenantId, rejected: 1);
            return Result(NationalAddressStatuses.Throttled, Messages.NationalAddressBusy);
        }

        var raw = await call(ct);
        var failed = raw.Outcome is NationalAddressProviderOutcome.Failed or NationalAddressProviderOutcome.PlatformLimit or NationalAddressProviderOutcome.Unauthorized;
        await RecordAsync(tenantId, requests: 1, failures: failed ? 1 : 0);
        if (!platformTest && quota > 0 && (used + 1) * 100 >= quota * Math.Clamp(alertPercent, 1, 100) && _gate.MarkAlerted(tenantId, MonthKey(Today)))
            _log.LogWarning("National address: tenant {TenantId} reached {Used}/{Quota} requests this month.", tenantId, used + 1, quota);

        if (failed)
        {
            _gate.Failed(raw.Outcome, raw.Error, _options.BreakerFailures, TimeSpan.FromMinutes(Math.Max(1, _options.BreakerMinutes)));
            return Result(NationalAddressStatuses.Unavailable, Messages.NationalAddressUnavailable);
        }
        _gate.Succeeded();

        var result = raw.Outcome == NationalAddressProviderOutcome.Ok
            ? Result(NationalAddressStatuses.Ok, verify ? Messages.NationalAddressVerified : null)
            : Result(NationalAddressStatuses.NotFound, Messages.NationalAddressNotFound);
        result.Found = verify ? raw.Outcome == NationalAddressProviderOutcome.Ok && raw.Found != false : null;
        result.Addresses = raw.Addresses;
        _cache.Set(cacheKey, result);
        _cache.RecordAddresses(raw.Addresses);
        return result;
    }

    public static NationalAddressResultDto Result(string status, string? message) => new() { Status = status, Message = message, CheckedAt = DateTime.UtcNow };

    public static NationalAddressResultDto Disabled(string reason) => new()
    {
        Status = NationalAddressStatuses.Disabled, Reason = reason, Message = DisabledMessage(reason), CheckedAt = DateTime.UtcNow,
    };

    /// <summary>يضيف إلى استهلاك يوم المنشأة (إدراج أو تحديث ذرّي)؛ الفشل يُسجَّل في سجل الخادم ولا يُرمى.</summary>
    public async Task RecordAsync(Guid tenantId, int requests = 0, int cacheHits = 0, int failures = 0, int rejected = 0)
    {
        var day = Today;
        var now = DateTime.UtcNow;
        try
        {
            await using var db = OpenCatalog();
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var updated = await db.Set<NationalAddressUsageDay>().Where(u => u.TenantId == tenantId && u.Day == day)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(u => u.Requests, u => u.Requests + requests)
                        .SetProperty(u => u.CacheHits, u => u.CacheHits + cacheHits)
                        .SetProperty(u => u.Failures, u => u.Failures + failures)
                        .SetProperty(u => u.Rejected, u => u.Rejected + rejected)
                        .SetProperty(u => u.LastAt, now), CancellationToken.None);
                if (updated > 0) return;
                try
                {
                    db.Add(new NationalAddressUsageDay
                    {
                        TenantId = tenantId, Day = day, Requests = requests, CacheHits = cacheHits, Failures = failures, Rejected = rejected, LastAt = now,
                    });
                    await db.SaveChangesAsync(CancellationToken.None);
                    return;
                }
                catch (DbUpdateException)
                {
                    db.ChangeTracker.Clear(); // أُدرج صف اليوم بطلب متزامن: يُحدَّث في المحاولة التالية
                }
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "National address: could not record usage for tenant {TenantId}.", tenantId);
        }
    }
}
