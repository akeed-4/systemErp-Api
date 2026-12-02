using System.Security.Cryptography;
using ERP.Service.Data;
using ERP.Service.Storage;
using Microsoft.AspNetCore.DataProtection;

namespace ERP.Service.Services.Shared;

/// <summary>
/// مساعدات التخزين المشتركة: الإعدادات، فتح قاعدة منشأة بعينها، بناء برنامج تشغيل المزود، والسجل. جداول التخزين في قاعدة الدليل؛
/// سجلات المرفقات ومحتوى مزود قاعدة البيانات في قاعدة المنشأة.
/// </summary>
public static class StorageCore
{
    public static async Task<StorageSettings> SettingsAsync(ErpDbContext catalog, CancellationToken ct)
        => await catalog.Set<StorageSettings>().AsNoTracking().FirstOrDefaultAsync(ct) ?? new StorageSettings();

    public static async Task<ErpDbContext> OpenTenantAsync(ITenantConnectionResolver resolver, Guid tenantId, CancellationToken ct)
    {
        var target = await resolver.ResolveAsync(tenantId, ct);
        var tenant = new TenantContext();
        tenant.SetTenant(tenantId);
        return new ErpDbContext(resolver.OptionsFor(target.ConnectionString), tenant);
    }

    /// <summary>برنامج تشغيل مزود محفوظ في سجل ملف ("db" أو معرّف مزود) لمنشأة وقاعدتها.</summary>
    public static async Task<IAttachmentStorage> DriverAsync(string provider, Guid tenantId, ErpDbContext tenantDb, ErpDbContext catalog,
        IDataProtectionProvider protection, TimeProvider clock, CancellationToken ct)
    {
        if (provider == AttachmentStorageProviders.Database) return new DbAttachmentStorage(tenantDb);
        if (!Guid.TryParseExact(provider, "N", out var id)) throw new InvalidOperationException($"مزود تخزين غير معروف: {provider}");
        var cfg = await catalog.Set<StorageProviderConfig>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct)
                  ?? throw new NotFoundException(Messages.StorageProviderNotFound);
        var settings = await SettingsAsync(catalog, ct);
        return StorageDrivers.Create(cfg, protection.CreateProtector(StorageDrivers.ProtectorPurpose), tenantId, clock, settings.LocalRootPath);
    }

    public static void Log(ErpDbContext catalog, TimeProvider clock, Guid? tenantId, string action, string? user, Guid? fileId = null,
        string? fileName = null, long? size = null, string? provider = null, bool success = true, string? message = null)
        => catalog.Add(new StorageOperationLog
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Action = action, FileId = fileId, FileName = fileName, Size = size, Provider = provider,
            UserName = user, Success = success, Message = message is { Length: > 500 } ? message[..500] : message,
            OccurredAt = clock.GetUtcNow().UtcDateTime,
        });

    public static string Status(long? quota, long used, StorageSettings s)
    {
        if (quota is null) return "unlimited";
        if (quota <= 0 || used >= quota) return "full";
        var pct = used * 100m / quota.Value;
        return pct >= s.WarnPercent ? "warn" : pct >= s.NotifyPercent ? "notify" : pct >= s.MonitorPercent ? "monitor" : "ok";
    }

    public static decimal? Percent(long? quota, long used) => quota is > 0 ? Math.Round(used * 100m / quota.Value, 1) : quota == 0 ? 100 : null;

    public static string Size(long bytes) => bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):0.##} GB"
        : bytes >= 1L << 20 ? $"{bytes / (double)(1L << 20):0.##} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    public static string Sha256(byte[] content) => Convert.ToHexString(SHA256.HashData(content));

    /// <summary>حجم مجلد (بايت) مع تجاهل ما لا يُقرأ.</summary>
    public static long FolderBytes(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return 0;
        long total = 0;
        try
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            foreach (var f in new DirectoryInfo(path).EnumerateFiles("*", options)) total += f.Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return total;
    }
}

/// <summary>يحلّ مزود التخزين للمنشأة الحالية.</summary>
public class StorageProviderRegistry : IStorageProviderRegistry
{
    private readonly ErpDbContext _db;
    private readonly IDataProtectionProvider _protection;
    private readonly TimeProvider _clock;

    public StorageProviderRegistry(ErpDbContext db, IDataProtectionProvider protection, TimeProvider clock)
    {
        _db = db; _protection = protection; _clock = clock;
    }

    public Task<IAttachmentStorage> GetAsync(string provider, CancellationToken ct = default)
        => StorageCore.DriverAsync(provider, _db.CurrentTenantId, _db, _db.Catalog, _protection, _clock, ct);

    public async Task<IAttachmentStorage> ForCurrentTenantAsync(CancellationToken ct = default)
    {
        var catalog = _db.Catalog;
        var tenantId = _db.CurrentTenantId;
        var chosen = await catalog.Set<TenantStorageQuota>().AsNoTracking().Where(q => q.TenantId == tenantId).Select(q => q.ProviderId).FirstOrDefaultAsync(ct);
        var cfg = chosen is { } id ? await catalog.Set<StorageProviderConfig>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.IsActive, ct) : null;
        cfg ??= await catalog.Set<StorageProviderConfig>().AsNoTracking().FirstOrDefaultAsync(p => p.IsDefault && p.IsActive, ct);
        return cfg is null
            ? new DbAttachmentStorage(_db)
            : await GetAsync(StorageDrivers.ProviderId(cfg.Id), ct);
    }

    public async Task<StorageTestResultDto> TestAsync(Guid providerId, CancellationToken ct = default)
    {
        var result = new StorageTestResultDto();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var driver = await StorageCore.DriverAsync(StorageDrivers.ProviderId(providerId), Guid.Empty, _db, _db.Catalog, _protection, _clock, ct);
            var probe = RandomNumberGenerator.GetBytes(256);
            var key = await driver.StoreAsync(Guid.NewGuid(), probe, ct);
            result.CanWrite = true;
            result.CanRead = (await driver.ReadAsync(key, ct)).AsSpan().SequenceEqual(probe);
            await driver.RemoveAsync(key, ct);
            result.CanDelete = true;
            result.Ok = result.CanRead;
            result.Message = result.Ok ? "OK" : "Read mismatch";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            result.Message = ex.Message;
        }
        result.LatencyMs = watch.ElapsedMilliseconds;
        return result;
    }
}

/// <summary>حصة المنشأة الحالية: حجز ذرّي بشرط الحد في عبارة UPDATE واحدة يمنع تجاوزه برفعات متزامنة.</summary>
public class StorageQuotaService : IStorageQuotaService
{
    private readonly ErpDbContext _db;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _clock;

    public StorageQuotaService(ErpDbContext db, ICurrentUser user, TimeProvider clock)
    {
        _db = db; _user = user; _clock = clock;
    }

    public async Task<IStorageReservation> ReserveAsync(long bytes, CancellationToken ct = default)
    {
        var catalog = _db.Catalog;
        var tenantId = _db.CurrentTenantId;
        var quota = await EnsureRowAsync(catalog, tenantId, ct);
        if (!quota.ArchivingEnabled) throw new ValidationFailedException(Messages.StorageArchivingDisabled);

        var reserved = await catalog.Set<TenantStorageQuota>()
            .Where(q => q.TenantId == tenantId && (q.QuotaBytes == null || q.UsedBytes + q.ReservedBytes + bytes <= q.QuotaBytes))
            .ExecuteUpdateAsync(s => s.SetProperty(q => q.ReservedBytes, q => q.ReservedBytes + bytes), ct);
        if (reserved == 0)
        {
            var row = await catalog.Set<TenantStorageQuota>().AsNoTracking().FirstAsync(q => q.TenantId == tenantId, ct);
            var available = Math.Max(0, (row.QuotaBytes ?? 0) - row.UsedBytes - row.ReservedBytes);
            StorageCore.Log(catalog, _clock, tenantId, StorageOperations.QuotaExceeded, UserName, size: bytes, success: false,
                message: $"required={bytes} available={available}");
            await catalog.SaveChangesAsync(ct);
            throw new ValidationFailedException(string.Format(Messages.StorageQuotaExceeded, StorageCore.Size(bytes), StorageCore.Size(available)));
        }
        return new StorageReservation(c => CommitAsync(tenantId, bytes, c), () => CancelAsync(tenantId, bytes));
    }

    public async Task ReleaseUsageAsync(Guid tenantId, long bytes, int files, CancellationToken ct = default)
        => await _db.Catalog.Set<TenantStorageQuota>().Where(q => q.TenantId == tenantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.UsedBytes, q => q.UsedBytes >= bytes ? q.UsedBytes - bytes : 0)
                .SetProperty(q => q.FileCount, q => q.FileCount >= files ? q.FileCount - files : 0), ct);

    public async Task<MyStorageUsageDto> MyUsageAsync(CancellationToken ct = default)
    {
        var catalog = _db.Catalog;
        var tenantId = _db.CurrentTenantId;
        var row = await catalog.Set<TenantStorageQuota>().AsNoTracking().FirstOrDefaultAsync(q => q.TenantId == tenantId, ct);
        var settings = await StorageCore.SettingsAsync(catalog, ct);
        if (row is null) return new MyStorageUsageDto { QuotaBytes = settings.DefaultQuotaBytes, UsedPercent = 0 };
        var status = StorageCore.Status(row.QuotaBytes, row.UsedBytes, settings);
        return new MyStorageUsageDto
        {
            QuotaBytes = row.QuotaBytes, UsedBytes = row.UsedBytes, UsedPercent = StorageCore.Percent(row.QuotaBytes, row.UsedBytes),
            Status = status, CanUpload = row.ArchivingEnabled && status != "full",
        };
    }

    private string? UserName => _user.Name ?? _user.Email;

    /// <summary>حجز لخدمات المرفقات القديمة (جداولها الخاصة) دون تغيير منشئاتها.</summary>
    public static Task<IStorageReservation> ReserveForAsync(ErpDbContext db, ICurrentUser user, long bytes, CancellationToken ct)
        => new StorageQuotaService(db, user, TimeProvider.System).ReserveAsync(bytes, ct);

    internal static async Task<TenantStorageQuota> EnsureRowAsync(ErpDbContext catalog, Guid tenantId, CancellationToken ct)
    {
        var row = await catalog.Set<TenantStorageQuota>().AsNoTracking().FirstOrDefaultAsync(q => q.TenantId == tenantId, ct);
        if (row != null) return row;
        var settings = await StorageCore.SettingsAsync(catalog, ct);
        row = new TenantStorageQuota { TenantId = tenantId, QuotaBytes = settings.DefaultQuotaBytes };
        try
        {
            catalog.Add(row);
            await catalog.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // أنشأه طلب متزامن
            catalog.Entry(row).State = EntityState.Detached;
            row = await catalog.Set<TenantStorageQuota>().AsNoTracking().FirstAsync(q => q.TenantId == tenantId, ct);
        }
        return row;
    }

    private async Task CommitAsync(Guid tenantId, long bytes, CancellationToken ct)
    {
        var catalog = _db.Catalog;
        var now = _clock.GetUtcNow().UtcDateTime;
        await catalog.Set<TenantStorageQuota>().Where(q => q.TenantId == tenantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.ReservedBytes, q => q.ReservedBytes >= bytes ? q.ReservedBytes - bytes : 0)
                .SetProperty(q => q.UsedBytes, q => q.UsedBytes + bytes)
                .SetProperty(q => q.FileCount, q => q.FileCount + 1)
                .SetProperty(q => q.UpdatedAt, now), ct);

        // مستويات التنبيه 50/75/90/100: يُسجَّل عبور المستوى مرة واحدة حتى ينخفض الاستهلاك
        var row = await catalog.Set<TenantStorageQuota>().FirstAsync(q => q.TenantId == tenantId, ct);
        if (row.QuotaBytes is not > 0) return;
        var settings = await StorageCore.SettingsAsync(catalog, ct);
        var pct = row.UsedBytes * 100m / row.QuotaBytes.Value;
        var level = pct >= 100 ? 100 : pct >= settings.WarnPercent ? settings.WarnPercent
            : pct >= settings.NotifyPercent ? settings.NotifyPercent : pct >= settings.MonitorPercent ? settings.MonitorPercent : 0;
        if (level == row.LastAlertLevel) return;
        if (level > row.LastAlertLevel)
            StorageCore.Log(catalog, _clock, tenantId, StorageOperations.QuotaAlert, UserName, success: level < settings.WarnPercent,
                message: $"{level}% ({StorageCore.Size(row.UsedBytes)} / {StorageCore.Size(row.QuotaBytes.Value)})");
        row.LastAlertLevel = level;
        await catalog.SaveChangesAsync(ct);
    }

    private async Task CancelAsync(Guid tenantId, long bytes)
        => await _db.Catalog.Set<TenantStorageQuota>().Where(q => q.TenantId == tenantId)
            .ExecuteUpdateAsync(s => s.SetProperty(q => q.ReservedBytes, q => q.ReservedBytes >= bytes ? q.ReservedBytes - bytes : 0));

}

/// <summary>إدارة التخزين لمدير المنصة: بيانات الدليل، وقواعد المنشآت تُفتح عند الحاجة لمحتوى ملف أو تعديل سجله.</summary>
public class StorageAdminService : IStorageAdminService
{
    private static readonly string[] AlertActions =
        { StorageOperations.QuotaAlert, StorageOperations.QuotaExceeded, StorageOperations.ServerAlert, StorageOperations.Failure };

    private readonly ErpDbContext _db;
    private readonly ITenantConnectionResolver _resolver;
    private readonly IDataProtectionProvider _protection;
    private readonly IStorageProviderRegistry _registry;
    private readonly ICurrentUser _user;
    private readonly TimeProvider _clock;

    public StorageAdminService(ErpDbContext db, ITenantConnectionResolver resolver, IDataProtectionProvider protection,
        IStorageProviderRegistry registry, ICurrentUser user, TimeProvider clock)
    {
        _db = db; _resolver = resolver; _protection = protection; _registry = registry; _user = user; _clock = clock;
    }

    private ErpDbContext Catalog => _db.Catalog;
    private string? UserName => _user.Name ?? _user.Email;
    private IQueryable<StoredFile> Files => Catalog.Set<StoredFile>().AsNoTracking();

    // ---------- لوحة المراقبة ----------

    public async Task<StorageDashboardDto> DashboardAsync(CancellationToken ct = default)
    {
        var settings = await StorageCore.SettingsAsync(Catalog, ct);
        var now = _clock.GetUtcNow().UtcDateTime;
        var providers = await ProvidersAsync(ct);
        var localIds = providers.Where(p => p.Kind == StorageProviderKinds.Local).Select(p => StorageDrivers.ProviderId(p.Id)).ToList();
        var names = await TenantNamesAsync(ct);
        var quotas = await Catalog.Set<TenantStorageQuota>().AsNoTracking().ToListAsync(ct);

        var dto = new StorageDashboardDto
        {
            Server = await ServerAsync(settings, ct),
            Providers = providers,
            ArchivedFiles = await Files.CountAsync(f => f.DeletedAt == null, ct),
            ArchiveBytes = await Files.SumAsync(f => (long?)f.Size, ct) ?? 0,
            DatabaseAttachmentBytes = await Files.Where(f => f.StorageProvider == AttachmentStorageProviders.Database).SumAsync(f => (long?)f.Size, ct) ?? 0,
            ExternalBytes = await Files.Where(f => f.StorageProvider != AttachmentStorageProviders.Database && !localIds.Contains(f.StorageProvider))
                .SumAsync(f => (long?)f.Size, ct) ?? 0,
            GrowthTodayBytes = await Files.Where(f => f.CreatedAt >= now.Date).SumAsync(f => (long?)f.Size, ct) ?? 0,
            GrowthMonthBytes = await Files.Where(f => f.CreatedAt >= new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc))
                .SumAsync(f => (long?)f.Size, ct) ?? 0,
            TenantsUsingStorage = quotas.Count(q => q.UsedBytes > 0),
        };
        foreach (var q in quotas)
        {
            var status = StorageCore.Status(q.QuotaBytes, q.UsedBytes, settings);
            if (status == "full") dto.TenantsOverLimit++;
            else if (status == "warn") dto.TenantsNearLimit++;
        }
        dto.ByTenant = quotas.OrderByDescending(q => q.UsedBytes).Take(10)
            .Select(q => new StorageNamedValueDto { Key = q.TenantId.ToString(), Label = names.GetValueOrDefault(q.TenantId, "-"), Bytes = q.UsedBytes, Count = q.FileCount })
            .ToList();
        dto.ByModule = await Files.Where(f => f.DeletedAt == null).GroupBy(f => f.OwnerType)
            .Select(g => new StorageNamedValueDto { Key = g.Key, Label = g.Key, Bytes = g.Sum(f => f.Size), Count = g.Count() })
            .OrderByDescending(x => x.Bytes).ToListAsync(ct);
        dto.ByType = await Files.Where(f => f.DeletedAt == null).GroupBy(f => f.ContentType)
            .Select(g => new StorageNamedValueDto { Key = g.Key, Label = g.Key, Bytes = g.Sum(f => f.Size), Count = g.Count() })
            .ToListAsync(ct);
        var since = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var months = await Files.Where(f => f.CreatedAt >= since).GroupBy(f => new { f.CreatedAt.Year, f.CreatedAt.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Bytes = g.Sum(f => f.Size), Count = g.Count() }).ToListAsync(ct);
        for (var m = since; m <= now; m = m.AddMonths(1))
        {
            var row = months.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
            dto.ByMonth.Add(new StorageNamedValueDto { Key = $"{m:yyyy-MM}", Label = $"{m:yyyy-MM}", Bytes = row?.Bytes ?? 0, Count = row?.Count ?? 0 });
        }
        return dto;
    }

    private async Task<ServerDiskDto> ServerAsync(StorageSettings settings, CancellationToken ct)
    {
        var dto = new ServerDiskDto();
        try
        {
            var drive = new DriveInfo(Path.GetPathRoot(AppContext.BaseDirectory)!);
            dto.Drive = drive.Name;
            dto.TotalBytes = drive.TotalSize;
            dto.FreeBytes = drive.AvailableFreeSpace;
            dto.UsedBytes = drive.TotalSize - drive.TotalFreeSpace;
            dto.UsedPercent = drive.TotalSize > 0 ? Math.Round(dto.UsedBytes * 100m / drive.TotalSize, 1) : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { }
        dto.AppFolderBytes = StorageCore.FolderBytes(AppContext.BaseDirectory);
        dto.LocalArchiveBytes = StorageCore.FolderBytes(settings.LocalRootPath ?? Path.Combine(AppContext.BaseDirectory, "storage"));
        dto.TempBytes = StorageCore.FolderBytes(Path.GetTempPath());
        try
        {
            dto.DatabaseBytes = await Catalog.Database
                .SqlQueryRaw<long>("SELECT CAST(SUM(CAST(size AS bigint)) * 8192 AS bigint) AS [Value] FROM sys.database_files").FirstAsync(ct);
            var backup = await Catalog.Database
                .SqlQueryRaw<DateTime?>("SELECT MAX(backup_finish_date) AS [Value] FROM msdb.dbo.backupset WHERE database_name = DB_NAME()").FirstAsync(ct);
            dto.LastBackupAt = backup?.ToString("u");
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { }
        return dto;
    }

    // ---------- المنشآت ----------

    public async Task<List<TenantStorageDto>> TenantsAsync(CancellationToken ct = default)
    {
        var settings = await StorageCore.SettingsAsync(Catalog, ct);
        var tenants = await Catalog.Set<Tenant>().IgnoreQueryFilters().AsNoTracking().Select(t => new { t.Id, t.NameAr }).ToListAsync(ct);
        var quotas = await Catalog.Set<TenantStorageQuota>().AsNoTracking().ToDictionaryAsync(q => q.TenantId, ct);
        var providers = await Catalog.Set<StorageProviderConfig>().AsNoTracking().ToListAsync(ct);
        var defaultName = providers.FirstOrDefault(p => p.IsDefault && p.IsActive)?.Name ?? "Database";
        return tenants.Select(t =>
        {
            var q = quotas.GetValueOrDefault(t.Id) ?? new TenantStorageQuota { TenantId = t.Id, QuotaBytes = settings.DefaultQuotaBytes };
            return ToDto(q, t.NameAr, providers, defaultName, settings);
        }).OrderByDescending(x => x.UsedPercent ?? 0).ThenBy(x => x.TenantName).ToList();
    }

    public async Task<TenantStorageDto> UpdateTenantAsync(Guid tenantId, UpdateTenantStorageRequest request, CancellationToken ct = default)
    {
        var name = await Catalog.Set<Tenant>().IgnoreQueryFilters().Where(t => t.Id == tenantId).Select(t => t.NameAr).FirstOrDefaultAsync(ct)
                   ?? throw new NotFoundException(Messages.StorageFileNotFound);
        if (!request.Unlimited && request.QuotaBytes is null or < 0) throw new ValidationFailedException(string.Format(Messages.StorageProviderInvalid, "Quota"));
        if (request.ProviderId is { } pid && !await Catalog.Set<StorageProviderConfig>().AnyAsync(p => p.Id == pid, ct))
            throw new NotFoundException(Messages.StorageProviderNotFound);

        await StorageQuotaService.EnsureRowAsync(Catalog, tenantId, ct);
        var row = await Catalog.Set<TenantStorageQuota>().FirstAsync(q => q.TenantId == tenantId, ct);
        var newQuota = request.Unlimited ? null : request.QuotaBytes;
        if (row.QuotaBytes != newQuota)
            StorageCore.Log(Catalog, _clock, tenantId, StorageOperations.QuotaChanged, UserName,
                message: $"{(row.QuotaBytes is { } a ? StorageCore.Size(a) : "∞")} → {(newQuota is { } b ? StorageCore.Size(b) : "∞")}");
        if (row.ProviderId != request.ProviderId)
            StorageCore.Log(Catalog, _clock, tenantId, StorageOperations.ProviderChanged, UserName, provider: request.ProviderId?.ToString("N"));
        if (row.ArchivingEnabled != request.ArchivingEnabled)
            StorageCore.Log(Catalog, _clock, tenantId, StorageOperations.QuotaChanged, UserName, message: $"archiving={request.ArchivingEnabled}");
        row.QuotaBytes = newQuota;
        row.ProviderId = request.ProviderId;
        row.ArchivingEnabled = request.ArchivingEnabled;
        row.LastAlertLevel = 0;
        row.UpdatedAt = _clock.GetUtcNow().UtcDateTime;
        await Catalog.SaveChangesAsync(ct);

        var settings = await StorageCore.SettingsAsync(Catalog, ct);
        var providers = await Catalog.Set<StorageProviderConfig>().AsNoTracking().ToListAsync(ct);
        return ToDto(row, name, providers, providers.FirstOrDefault(p => p.IsDefault)?.Name ?? "Database", settings);
    }

    private static TenantStorageDto ToDto(TenantStorageQuota q, string name, List<StorageProviderConfig> providers, string defaultName, StorageSettings s)
        => new()
        {
            TenantId = q.TenantId, TenantName = name, QuotaBytes = q.QuotaBytes, UsedBytes = q.UsedBytes, ReservedBytes = q.ReservedBytes,
            RemainingBytes = q.QuotaBytes is { } quota ? Math.Max(0, quota - q.UsedBytes) : null,
            UsedPercent = StorageCore.Percent(q.QuotaBytes, q.UsedBytes), FileCount = q.FileCount, ProviderId = q.ProviderId,
            ProviderName = q.ProviderId is { } id ? providers.FirstOrDefault(p => p.Id == id)?.Name ?? "-" : defaultName,
            ArchivingEnabled = q.ArchivingEnabled, Status = StorageCore.Status(q.QuotaBytes, q.UsedBytes, s),
        };

    // ---------- المزودون ----------

    public async Task<List<StorageProviderDto>> ProvidersAsync(CancellationToken ct = default)
    {
        var rows = await Catalog.Set<StorageProviderConfig>().AsNoTracking().OrderByDescending(p => p.IsDefault).ThenBy(p => p.Name).ToListAsync(ct);
        var usage = await Files.Where(f => f.DeletedAt == null).GroupBy(f => f.StorageProvider)
            .Select(g => new { g.Key, Bytes = g.Sum(f => f.Size), Count = g.Count() }).ToListAsync(ct);
        var names = await TenantNamesAsync(ct);
        var links = await Catalog.Set<TenantStorageQuota>().AsNoTracking().Where(q => q.ProviderId != null)
            .Select(q => new { q.TenantId, q.ProviderId }).ToListAsync(ct);
        return rows.Select(p =>
        {
            var u = usage.FirstOrDefault(x => x.Key == StorageDrivers.ProviderId(p.Id));
            return new StorageProviderDto
            {
                Id = p.Id, Name = p.Name, Kind = p.Kind, Endpoint = p.Endpoint, Bucket = p.Bucket, Region = p.Region,
                HasCredentials = !string.IsNullOrEmpty(p.AccessKeyProtected), CapacityBytes = p.CapacityBytes, IsDefault = p.IsDefault,
                IsActive = p.IsActive, LastTestAt = p.LastTestAt, LastTestOk = p.LastTestOk, LastTestMessage = p.LastTestMessage,
                UsedBytes = u?.Bytes ?? 0, FileCount = u?.Count ?? 0,
                Tenants = links.Where(l => l.ProviderId == p.Id).Select(l => names.GetValueOrDefault(l.TenantId, "-")).ToList(),
            };
        }).ToList();
    }

    public async Task<StorageProviderDto> SaveProviderAsync(Guid? id, SaveStorageProviderRequest request, CancellationToken ct = default)
    {
        var kind = (request.Kind ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(request.Name) || !StorageProviderKinds.All.Contains(kind))
            throw new ValidationFailedException(string.Format(Messages.StorageProviderInvalid, "Name/Kind"));
        StorageProviderConfig row;
        if (id is { } existing)
            row = await Catalog.Set<StorageProviderConfig>().FirstOrDefaultAsync(p => p.Id == existing, ct)
                  ?? throw new NotFoundException(Messages.StorageProviderNotFound);
        else
        {
            row = new StorageProviderConfig { Id = Guid.NewGuid(), CreatedAt = _clock.GetUtcNow().UtcDateTime };
            Catalog.Add(row);
        }
        var protector = _protection.CreateProtector(StorageDrivers.ProtectorPurpose);
        row.Name = request.Name.Trim();
        row.Kind = kind;
        row.Endpoint = Clean(request.Endpoint);
        row.Bucket = Clean(request.Bucket);
        row.Region = Clean(request.Region);
        if (!string.IsNullOrWhiteSpace(request.AccessKey)) row.AccessKeyProtected = protector.Protect(request.AccessKey.Trim());
        if (!string.IsNullOrWhiteSpace(request.SecretKey)) row.SecretKeyProtected = protector.Protect(request.SecretKey.Trim());
        row.CapacityBytes = request.CapacityBytes;
        row.IsActive = request.IsActive;
        row.IsDefault = request.IsDefault && request.IsActive;
        if (kind != StorageProviderKinds.Local)
        {
            if (row.Bucket is null || row.AccessKeyProtected is null || row.SecretKeyProtected is null
                || (kind is StorageProviderKinds.External or StorageProviderKinds.CloudflareR2 && row.Endpoint is null))
                throw new ValidationFailedException(string.Format(Messages.StorageProviderInvalid, "Endpoint/Bucket/Keys"));
        }
        if (row.IsDefault)
            await Catalog.Set<StorageProviderConfig>().Where(p => p.Id != row.Id && p.IsDefault)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsDefault, false), ct);
        StorageCore.Log(Catalog, _clock, null, StorageOperations.ProviderChanged, UserName, provider: StorageDrivers.ProviderId(row.Id),
            message: id is null ? $"created {row.Name}" : $"updated {row.Name}");
        await Catalog.SaveChangesAsync(ct);
        return (await ProvidersAsync(ct)).First(p => p.Id == row.Id);
    }

    public async Task DeleteProviderAsync(Guid id, CancellationToken ct = default)
    {
        var key = StorageDrivers.ProviderId(id);
        if (await Files.AnyAsync(f => f.StorageProvider == key || f.MoveTarget == key, ct)
            || await Catalog.Set<TenantStorageQuota>().AnyAsync(q => q.ProviderId == id, ct))
            throw new ValidationFailedException(Messages.StorageProviderInUse);
        var n = await Catalog.Set<StorageProviderConfig>().Where(p => p.Id == id).ExecuteDeleteAsync(ct);
        if (n == 0) throw new NotFoundException(Messages.StorageProviderNotFound);
        StorageCore.Log(Catalog, _clock, null, StorageOperations.ProviderChanged, UserName, provider: key, message: "deleted");
        await Catalog.SaveChangesAsync(ct);
    }

    public async Task<StorageTestResultDto> TestProviderAsync(Guid id, CancellationToken ct = default)
    {
        var row = await Catalog.Set<StorageProviderConfig>().FirstOrDefaultAsync(p => p.Id == id, ct)
                  ?? throw new NotFoundException(Messages.StorageProviderNotFound);
        var result = await _registry.TestAsync(id, ct);
        row.LastTestAt = _clock.GetUtcNow().UtcDateTime;
        row.LastTestOk = result.Ok;
        row.LastTestMessage = result.Message is { Length: > 300 } m ? m[..300] : result.Message;
        if (!result.Ok)
            StorageCore.Log(Catalog, _clock, null, StorageOperations.Failure, UserName, provider: StorageDrivers.ProviderId(id), success: false,
                message: $"connection test: {result.Message}");
        await Catalog.SaveChangesAsync(ct);
        return result;
    }

    // ---------- الملفات ----------

    public async Task<StoragePageDto<StoredFileDto>> FilesAsync(StoredFileQuery q, CancellationToken ct = default)
    {
        var rows = Files;
        if (q.TenantId is { } t) rows = rows.Where(f => f.TenantId == t);
        if (!string.IsNullOrWhiteSpace(q.Search)) rows = rows.Where(f => f.FileName.Contains(q.Search) || f.StorageKey.Contains(q.Search));
        if (!string.IsNullOrWhiteSpace(q.OwnerType)) rows = rows.Where(f => f.OwnerType == q.OwnerType);
        if (!string.IsNullOrWhiteSpace(q.Category)) rows = rows.Where(f => f.Category == q.Category);
        if (!string.IsNullOrWhiteSpace(q.Provider)) rows = rows.Where(f => f.StorageProvider == q.Provider);
        if (!string.IsNullOrWhiteSpace(q.UploadedBy)) rows = rows.Where(f => f.UploadedBy != null && f.UploadedBy.Contains(q.UploadedBy));
        if (q.FileType == "pdf") rows = rows.Where(f => f.ContentType == "application/pdf");
        else if (q.FileType == "image") rows = rows.Where(f => f.ContentType.StartsWith("image/"));
        else if (q.FileType == "other") rows = rows.Where(f => f.ContentType != "application/pdf" && !f.ContentType.StartsWith("image/"));
        if (q.From is { } from) rows = rows.Where(f => f.CreatedAt >= from);
        if (q.To is { } to) rows = rows.Where(f => f.CreatedAt < to.Date.AddDays(1));
        if (q.MinSize is { } min) rows = rows.Where(f => f.Size >= min);
        if (q.MaxSize is { } max) rows = rows.Where(f => f.Size <= max);
        rows = q.State switch
        {
            "deleted" => rows.Where(f => f.DeletedAt != null),
            "all" => rows,
            "failed_move" => rows.Where(f => f.MoveError != null),
            "unhealthy" => rows.Where(f => f.Health != "ok"),
            _ => rows.Where(f => f.DeletedAt == null),
        };
        var total = await rows.CountAsync(ct);
        rows = q.Sort == "size" ? rows.OrderByDescending(f => f.Size) : rows.OrderByDescending(f => f.CreatedAt);
        var size = Math.Clamp(q.PageSize, 1, 200);
        var items = await rows.Skip((Math.Max(1, q.Page) - 1) * size).Take(size).ToListAsync(ct);
        return new StoragePageDto<StoredFileDto> { Total = total, Items = await MapAsync(items, ct) };
    }

    public async Task<StoredFileDto> FileAsync(Guid id, CancellationToken ct = default)
        => (await MapAsync(new List<StoredFile> { await FindAsync(id, ct) }, ct))[0];

    public async Task<DocumentAttachmentFileDto> DownloadAsync(Guid id, CancellationToken ct = default)
    {
        var file = await FindAsync(id, ct);
        await using var tenantDb = await StorageCore.OpenTenantAsync(_resolver, file.TenantId, ct);
        var driver = await StorageCore.DriverAsync(file.StorageProvider, file.TenantId, tenantDb, Catalog, _protection, _clock, ct);
        var content = await driver.ReadAsync(file.StorageKey, ct);
        StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Download, UserName, file.Id, file.FileName, file.Size, file.StorageProvider,
            message: "platform admin");
        await Catalog.SaveChangesAsync(ct);
        return new DocumentAttachmentFileDto(file.FileName, file.ContentType, content);
    }

    public async Task<StorageDownloadLinkDto> CreateLinkAsync(Guid id, CancellationToken ct = default)
    {
        await FindAsync(id, ct);
        var expires = _clock.GetUtcNow().UtcDateTime.AddMinutes(10);
        var token = LinkProtector().Protect($"{id:N}|{expires.Ticks}");
        return new StorageDownloadLinkDto { Url = $"api/v1/storage-links/{Uri.EscapeDataString(token)}", ExpiresAt = expires };
    }

    public async Task<DocumentAttachmentFileDto> DownloadByLinkAsync(string token, CancellationToken ct = default)
    {
        Guid id;
        try
        {
            var parts = LinkProtector().Unprotect(token).Split('|');
            if (parts.Length != 2 || long.Parse(parts[1]) < _clock.GetUtcNow().UtcDateTime.Ticks) throw new FormatException();
            id = Guid.ParseExact(parts[0], "N");
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException or OverflowException)
        {
            throw new ForbiddenException(Messages.StorageLinkExpired);
        }
        return await DownloadAsync(id, ct);
    }

    private IDataProtector LinkProtector() => _protection.CreateProtector("ERP.Storage.Links");

    public async Task DeleteFileAsync(Guid id, bool permanent, CancellationToken ct = default)
    {
        var file = await FindAsync(id, ct);
        var now = _clock.GetUtcNow().UtcDateTime;
        if (permanent)
        {
            var settings = await StorageCore.SettingsAsync(Catalog, ct);
            if (file.DeletedAt is null || file.DeletedAt > now.AddDays(-settings.RetentionDays))
                throw new ValidationFailedException(Messages.StorageRetentionNotExpired);
            await StorageMaintenanceService.PurgeOneAsync(file, Catalog, _resolver, _protection, _clock, UserName, ct);
            return;
        }
        if (file.DeletedAt != null) return;
        await using (var tenantDb = await StorageCore.OpenTenantAsync(_resolver, file.TenantId, ct))
            await tenantDb.Set<DocumentAttachment>().Where(a => a.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.DeletedAt, now).SetProperty(a => a.DeletedBy, UserName), ct);
        await Catalog.Set<StoredFile>().Where(f => f.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.DeletedAt, now).SetProperty(f => f.DeletedBy, UserName), ct);
        StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Delete, UserName, file.Id, file.FileName, file.Size, file.StorageProvider);
        await Catalog.SaveChangesAsync(ct);
    }

    public async Task RestoreFileAsync(Guid id, CancellationToken ct = default)
    {
        var file = await FindAsync(id, ct);
        if (file.DeletedAt is null) return;
        await using (var tenantDb = await StorageCore.OpenTenantAsync(_resolver, file.TenantId, ct))
            await tenantDb.Set<DocumentAttachment>().Where(a => a.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.DeletedAt, (DateTime?)null).SetProperty(a => a.DeletedBy, (string?)null), ct);
        await Catalog.Set<StoredFile>().Where(f => f.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.DeletedAt, (DateTime?)null).SetProperty(f => f.DeletedBy, (string?)null), ct);
        StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Restore, UserName, file.Id, file.FileName, file.Size, file.StorageProvider);
        await Catalog.SaveChangesAsync(ct);
    }

    public async Task<int> QueueMoveAsync(MoveFilesRequest request, CancellationToken ct = default)
    {
        if (!await Catalog.Set<StorageProviderConfig>().AnyAsync(p => p.Id == request.TargetProviderId && p.IsActive, ct))
            throw new NotFoundException(Messages.StorageProviderNotFound);
        var target = StorageDrivers.ProviderId(request.TargetProviderId);
        var rows = Catalog.Set<StoredFile>().Where(f => f.StorageProvider != target);
        if (request.FileIds.Count > 0) rows = rows.Where(f => request.FileIds.Contains(f.Id));
        else if (!string.IsNullOrWhiteSpace(request.FromProvider)) rows = rows.Where(f => f.StorageProvider == request.FromProvider);
        else throw new ValidationFailedException(string.Format(Messages.StorageProviderInvalid, "FileIds/FromProvider"));
        if (request.TenantId is { } t) rows = rows.Where(f => f.TenantId == t);
        var n = await rows.ExecuteUpdateAsync(s => s
            .SetProperty(f => f.MoveTarget, target).SetProperty(f => f.MoveAttempts, 0).SetProperty(f => f.MoveError, (string?)null), ct);
        StorageCore.Log(Catalog, _clock, request.TenantId, StorageOperations.Move, UserName, provider: target, message: $"queued {n} files");
        await Catalog.SaveChangesAsync(ct);
        return n;
    }

    public async Task<StorageMoveStatusDto> MoveStatusAsync(CancellationToken ct = default)
    {
        var failed = await Files.Where(f => f.MoveError != null).OrderByDescending(f => f.CreatedAt).Take(100).ToListAsync(ct);
        return new StorageMoveStatusDto
        {
            Pending = await Files.CountAsync(f => f.MoveTarget != null && f.MoveError == null, ct),
            Failed = await Files.CountAsync(f => f.MoveError != null, ct),
            FailedItems = await MapAsync(failed, ct),
        };
    }

    public Task<int> RetryFailedMovesAsync(CancellationToken ct = default)
        => Catalog.Set<StoredFile>().Where(f => f.MoveError != null && f.MoveTarget != null)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.MoveError, (string?)null).SetProperty(f => f.MoveAttempts, 0), ct);

    // ---------- السجل والإعدادات ----------

    public async Task<StoragePageDto<StorageLogDto>> LogsAsync(StorageLogQuery q, CancellationToken ct = default)
    {
        var rows = Catalog.Set<StorageOperationLog>().AsNoTracking();
        if (q.TenantId is { } t) rows = rows.Where(l => l.TenantId == t);
        if (!string.IsNullOrWhiteSpace(q.Action)) rows = rows.Where(l => l.Action == q.Action);
        if (q.Success is { } ok) rows = rows.Where(l => l.Success == ok);
        if (q.AlertsOnly) rows = rows.Where(l => AlertActions.Contains(l.Action));
        if (q.From is { } from) rows = rows.Where(l => l.OccurredAt >= from);
        if (q.To is { } to) rows = rows.Where(l => l.OccurredAt < to.Date.AddDays(1));
        var total = await rows.CountAsync(ct);
        var size = Math.Clamp(q.PageSize, 1, 200);
        var items = await rows.OrderByDescending(l => l.OccurredAt).Skip((Math.Max(1, q.Page) - 1) * size).Take(size).ToListAsync(ct);
        var names = await TenantNamesAsync(ct);
        return new StoragePageDto<StorageLogDto>
        {
            Total = total,
            Items = items.Select(l => new StorageLogDto
            {
                Id = l.Id, TenantId = l.TenantId, TenantName = l.TenantId is { } id ? names.GetValueOrDefault(id) : null, Action = l.Action,
                FileId = l.FileId, FileName = l.FileName, Size = l.Size, Provider = l.Provider, UserName = l.UserName, Success = l.Success,
                Message = l.Message, OccurredAt = l.OccurredAt,
            }).ToList(),
        };
    }

    public async Task<StorageSettingsDto> SettingsAsync(CancellationToken ct = default)
    {
        var s = await StorageCore.SettingsAsync(Catalog, ct);
        return new StorageSettingsDto
        {
            RetentionDays = s.RetentionDays, MonitorPercent = s.MonitorPercent, NotifyPercent = s.NotifyPercent, WarnPercent = s.WarnPercent,
            ServerAlertPercent = s.ServerAlertPercent, DefaultQuotaBytes = s.DefaultQuotaBytes, MaxFileMb = s.MaxFileMb, LocalRootPath = s.LocalRootPath,
        };
    }

    public async Task<StorageSettingsDto> SaveSettingsAsync(StorageSettingsDto r, CancellationToken ct = default)
    {
        if (r.RetentionDays < 0 || !(0 < r.MonitorPercent && r.MonitorPercent < r.NotifyPercent && r.NotifyPercent < r.WarnPercent && r.WarnPercent < 100)
            || r.ServerAlertPercent is < 1 or > 100 || r.MaxFileMb is < 1 or > 10)
            throw new ValidationFailedException(string.Format(Messages.StorageProviderInvalid, "Settings"));
        var row = await Catalog.Set<StorageSettings>().FirstOrDefaultAsync(ct);
        if (row is null) { row = new StorageSettings { Id = 1 }; Catalog.Add(row); }
        row.RetentionDays = r.RetentionDays; row.MonitorPercent = r.MonitorPercent; row.NotifyPercent = r.NotifyPercent;
        row.WarnPercent = r.WarnPercent; row.ServerAlertPercent = r.ServerAlertPercent; row.DefaultQuotaBytes = r.DefaultQuotaBytes;
        row.MaxFileMb = r.MaxFileMb; row.LocalRootPath = Clean(r.LocalRootPath);
        await Catalog.SaveChangesAsync(ct);
        return await SettingsAsync(ct);
    }

    // ---------- الفهرسة والفحص ----------

    public async Task<StorageIntegrityReportDto> ReindexAndVerifyAsync(Guid? tenantId, bool verifyContent, CancellationToken ct = default)
    {
        var report = new StorageIntegrityReportDto();
        var tenants = tenantId is { } one ? new List<Guid> { one }
            : await Catalog.Set<Tenant>().IgnoreQueryFilters().Select(t => t.Id).ToListAsync(ct);
        foreach (var tid in tenants)
        {
            try { await ReindexTenantAsync(tid, verifyContent, report, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                StorageCore.Log(Catalog, _clock, tid, StorageOperations.Failure, UserName, success: false, message: $"reindex: {ex.Message}");
                await Catalog.SaveChangesAsync(ct);
            }
        }
        return report;
    }

    private async Task ReindexTenantAsync(Guid tenantId, bool verify, StorageIntegrityReportDto report, CancellationToken ct)
    {
        await using var tenantDb = await StorageCore.OpenTenantAsync(_resolver, tenantId, ct);
        var attachments = await tenantDb.Set<DocumentAttachment>().AsNoTracking().ToListAsync(ct);
        var index = await Catalog.Set<StoredFile>().Where(f => f.TenantId == tenantId).ToDictionaryAsync(f => f.Id, ct);
        foreach (var a in attachments)
        {
            if (!index.TryGetValue(a.Id, out var f))
            {
                f = new StoredFile { Id = a.Id, TenantId = tenantId };
                Catalog.Add(f);
                report.Indexed++;
            }
            StorageIndex.Copy(a, f);
            if (verify)
            {
                report.Checked++;
                try
                {
                    var driver = await StorageCore.DriverAsync(a.StorageProvider, tenantId, tenantDb, Catalog, _protection, _clock, ct);
                    var content = await driver.ReadAsync(a.StorageKey, ct);
                    f.Health = string.Equals(StorageCore.Sha256(content), a.Checksum, StringComparison.OrdinalIgnoreCase) ? "ok" : "corrupt";
                }
                catch (Exception ex) when (ex is NotFoundException or InvalidOperationException or IOException or HttpRequestException)
                {
                    f.Health = "missing";
                }
                if (f.Health == "missing") report.Missing++;
                if (f.Health == "corrupt") report.Corrupt++;
                f.CheckedAt = _clock.GetUtcNow().UtcDateTime;
            }
        }
        // فهرس بلا سجل مرفق، ومحتوى بلا سجل: ملفات غير مرتبطة
        var ids = attachments.Select(a => a.Id).ToHashSet();
        foreach (var stale in index.Values.Where(f => !ids.Contains(f.Id)))
        {
            Catalog.Remove(stale);
            report.Orphans++;
        }
        report.Orphans += await tenantDb.Set<DocumentAttachmentContent>().AsNoTracking()
            .CountAsync(c => !tenantDb.Set<DocumentAttachment>().Any(a => a.Id == c.AttachmentId), ct);

        // الاستهلاك الفعلي: المرفقات المشتركة (حتى المحذوفة مؤقتاً حتى تُطهَّر) ومرفقات الوحدات القديمة في قاعدة المنشأة
        long legacy = (await tenantDb.Set<LeaveAttachment>().SumAsync(x => (long?)x.Size, ct) ?? 0)
                      + (await tenantDb.Set<ContractAttachment>().SumAsync(x => (long?)x.Size, ct) ?? 0)
                      + (await tenantDb.Set<ContractCertificateItemAttachment>().SumAsync(x => (long?)x.Size, ct) ?? 0)
                      + (await tenantDb.Set<SiteReportItemAttachment>().SumAsync(x => (long?)x.Size, ct) ?? 0);
        int legacyCount = await tenantDb.Set<LeaveAttachment>().CountAsync(ct) + await tenantDb.Set<ContractAttachment>().CountAsync(ct)
                          + await tenantDb.Set<ContractCertificateItemAttachment>().CountAsync(ct) + await tenantDb.Set<SiteReportItemAttachment>().CountAsync(ct);
        await StorageQuotaService.EnsureRowAsync(Catalog, tenantId, ct);
        var quota = await Catalog.Set<TenantStorageQuota>().FirstAsync(q => q.TenantId == tenantId, ct);
        quota.UsedBytes = attachments.Sum(a => a.Size) + legacy;
        quota.FileCount = attachments.Count + legacyCount;
        quota.UpdatedAt = _clock.GetUtcNow().UtcDateTime;
        await Catalog.SaveChangesAsync(ct);
    }

    // ---------- مساعدات ----------

    private async Task<StoredFile> FindAsync(Guid id, CancellationToken ct)
        => await Files.FirstOrDefaultAsync(f => f.Id == id, ct) ?? throw new NotFoundException(Messages.StorageFileNotFound);

    private Task<Dictionary<Guid, string>> TenantNamesAsync(CancellationToken ct)
        => Catalog.Set<Tenant>().IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.NameAr, ct);

    private async Task<List<StoredFileDto>> MapAsync(List<StoredFile> items, CancellationToken ct)
    {
        var names = await TenantNamesAsync(ct);
        var providers = await Catalog.Set<StorageProviderConfig>().AsNoTracking().ToDictionaryAsync(p => StorageDrivers.ProviderId(p.Id), p => p.Name, ct);
        return items.Select(f => new StoredFileDto
        {
            Id = f.Id, TenantId = f.TenantId, TenantName = names.GetValueOrDefault(f.TenantId, "-"), OwnerType = f.OwnerType, OwnerId = f.OwnerId,
            Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, Size = f.Size, Checksum = f.Checksum,
            StorageProvider = f.StorageProvider,
            ProviderName = f.StorageProvider == AttachmentStorageProviders.Database ? "Database" : providers.GetValueOrDefault(f.StorageProvider, f.StorageProvider),
            StorageKey = f.StorageKey, UploadedBy = f.UploadedBy, CreatedAt = f.CreatedAt, DeletedAt = f.DeletedAt, DeletedBy = f.DeletedBy,
            Health = f.Health, MoveTarget = f.MoveTarget, MoveError = f.MoveError,
        }).ToList();
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

/// <summary>نسخ بيانات المرفق الوصفية إلى فهرس الأرشيف.</summary>
public static class StorageIndex
{
    public static void Copy(DocumentAttachment a, StoredFile f)
    {
        f.OwnerType = a.OwnerType; f.OwnerId = a.OwnerId; f.Category = a.Category; f.FileName = a.FileName; f.ContentType = a.ContentType;
        f.Size = a.Size; f.Checksum = a.Checksum; f.StorageProvider = a.StorageProvider; f.StorageKey = a.StorageKey; f.UploadedBy = a.UploadedBy;
        f.UploadedByUserId = a.UploadedByUserId; f.CreatedAt = a.CreatedAt; f.DeletedAt = a.DeletedAt; f.DeletedBy = a.DeletedBy;
    }
}

/// <summary>
/// صيانة التخزين في الخلفية (يستدعيها عامل دوري بلا مستخدم): النقل بين المزودين بنسخ ثم تحقق بالبصمة ثم تحديث السجل ثم حذف القديم،
/// والحذف النهائي بعد فترة الاحتفاظ، وتنبيه امتلاء قرص الخادم.
/// </summary>
public class StorageMaintenanceService : IStorageMaintenanceService
{
    private const int MaxMoveAttempts = 5;
    private const string SystemUser = "system";
    private readonly ErpDbContext _db;
    private readonly ITenantConnectionResolver _resolver;
    private readonly IDataProtectionProvider _protection;
    private readonly TimeProvider _clock;

    public StorageMaintenanceService(ErpDbContext db, ITenantConnectionResolver resolver, IDataProtectionProvider protection, TimeProvider clock)
    {
        _db = db; _resolver = resolver; _protection = protection; _clock = clock;
    }

    private ErpDbContext Catalog => _db.Catalog;

    public async Task<int> ProcessMovesAsync(int batch, CancellationToken ct = default)
    {
        var due = await Catalog.Set<StoredFile>().Where(f => f.MoveTarget != null && f.MoveError == null && f.MoveAttempts < MaxMoveAttempts)
            .OrderBy(f => f.CreatedAt).Take(batch).ToListAsync(ct);
        var moved = 0;
        foreach (var group in due.GroupBy(f => f.TenantId))
        {
            await using var tenantDb = await StorageCore.OpenTenantAsync(_resolver, group.Key, ct);
            foreach (var file in group)
            {
                try
                {
                    await MoveOneAsync(file, tenantDb, ct);
                    moved++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    file.MoveAttempts++;
                    if (file.MoveAttempts >= MaxMoveAttempts) file.MoveError = ex.Message is { Length: > 300 } m ? m[..300] : ex.Message;
                    StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Move, SystemUser, file.Id, file.FileName, file.Size, file.MoveTarget,
                        success: false, message: ex.Message);
                }
                await Catalog.SaveChangesAsync(ct);
            }
        }
        return moved;
    }

    private async Task MoveOneAsync(StoredFile file, ErpDbContext tenantDb, CancellationToken ct)
    {
        var attachment = await tenantDb.Set<DocumentAttachment>().FirstOrDefaultAsync(a => a.Id == file.Id, ct)
                         ?? throw new NotFoundException(Messages.StorageFileNotFound);
        var source = await StorageCore.DriverAsync(attachment.StorageProvider, file.TenantId, tenantDb, Catalog, _protection, _clock, ct);
        var target = await StorageCore.DriverAsync(file.MoveTarget!, file.TenantId, tenantDb, Catalog, _protection, _clock, ct);
        var content = await source.ReadAsync(attachment.StorageKey, ct);
        if (!string.Equals(StorageCore.Sha256(content), attachment.Checksum, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Checksum mismatch at source");

        var newKey = await target.StoreAsync(attachment.Id, content, ct);
        if (target is DbAttachmentStorage) await tenantDb.SaveChangesAsync(ct);
        var copy = await target.ReadAsync(newKey, ct);
        if (!string.Equals(StorageCore.Sha256(copy), attachment.Checksum, StringComparison.OrdinalIgnoreCase))
        {
            await target.RemoveAsync(newKey, ct);
            throw new InvalidOperationException("Checksum mismatch at destination");
        }

        var (oldProvider, oldKey) = (attachment.StorageProvider, attachment.StorageKey);
        attachment.StorageProvider = target.Provider;
        attachment.StorageKey = newKey;
        await tenantDb.SaveChangesAsync(ct);
        file.StorageProvider = target.Provider;
        file.StorageKey = newKey;
        file.MoveTarget = null;
        file.MoveAttempts = 0;
        file.MoveError = null;
        await Catalog.SaveChangesAsync(ct);

        // النسخة القديمة تُحذف بعد نجاح التحقق والتحديث فقط
        await source.RemoveAsync(oldKey, ct);
        if (source is DbAttachmentStorage) await tenantDb.SaveChangesAsync(ct);
        StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Move, SystemUser, file.Id, file.FileName, file.Size, target.Provider,
            message: $"{oldProvider} → {target.Provider}");
    }

    public async Task<int> PurgeExpiredAsync(CancellationToken ct = default)
    {
        var settings = await StorageCore.SettingsAsync(Catalog, ct);
        var cutoff = _clock.GetUtcNow().UtcDateTime.AddDays(-settings.RetentionDays);
        var due = await Catalog.Set<StoredFile>().AsNoTracking().Where(f => f.DeletedAt != null && f.DeletedAt < cutoff).Take(200).ToListAsync(ct);
        foreach (var file in due)
        {
            try { await PurgeOneAsync(file, Catalog, _resolver, _protection, _clock, SystemUser, ct); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                StorageCore.Log(Catalog, _clock, file.TenantId, StorageOperations.Failure, SystemUser, file.Id, file.FileName, success: false,
                    message: $"purge: {ex.Message}");
                await Catalog.SaveChangesAsync(ct);
            }
        }
        return due.Count;
    }

    internal static async Task PurgeOneAsync(StoredFile file, ErpDbContext catalog, ITenantConnectionResolver resolver, IDataProtectionProvider protection,
        TimeProvider clock, string? user, CancellationToken ct)
    {
        await using (var tenantDb = await StorageCore.OpenTenantAsync(resolver, file.TenantId, ct))
        {
            var driver = await StorageCore.DriverAsync(file.StorageProvider, file.TenantId, tenantDb, catalog, protection, clock, ct);
            await driver.RemoveAsync(file.StorageKey, ct);
            await tenantDb.Set<DocumentAttachment>().Where(a => a.Id == file.Id).ExecuteDeleteAsync(ct);
            await tenantDb.SaveChangesAsync(ct);
        }
        await catalog.Set<StoredFile>().Where(f => f.Id == file.Id).ExecuteDeleteAsync(ct);
        await catalog.Set<TenantStorageQuota>().Where(q => q.TenantId == file.TenantId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(q => q.UsedBytes, q => q.UsedBytes >= file.Size ? q.UsedBytes - file.Size : 0)
                .SetProperty(q => q.FileCount, q => q.FileCount > 0 ? q.FileCount - 1 : 0), ct);
        StorageCore.Log(catalog, clock, file.TenantId, StorageOperations.Purge, user, file.Id, file.FileName, file.Size, file.StorageProvider);
        await catalog.SaveChangesAsync(ct);
    }

    public async Task CheckServerAsync(CancellationToken ct = default)
    {
        var settings = await StorageCore.SettingsAsync(Catalog, ct);
        DriveInfo drive;
        try { drive = new DriveInfo(Path.GetPathRoot(AppContext.BaseDirectory)!); }
        catch (ArgumentException) { return; }
        if (drive.TotalSize <= 0) return;
        var pct = (drive.TotalSize - drive.TotalFreeSpace) * 100m / drive.TotalSize;
        if (pct < settings.ServerAlertPercent) return;
        var since = _clock.GetUtcNow().UtcDateTime.AddHours(-6);
        if (await Catalog.Set<StorageOperationLog>().AnyAsync(l => l.Action == StorageOperations.ServerAlert && l.OccurredAt >= since, ct)) return;
        StorageCore.Log(Catalog, _clock, null, StorageOperations.ServerAlert, SystemUser, success: false,
            message: $"{drive.Name} {pct:0.#}% ({StorageCore.Size(drive.AvailableFreeSpace)} free)");
        await Catalog.SaveChangesAsync(ct);
    }
}
