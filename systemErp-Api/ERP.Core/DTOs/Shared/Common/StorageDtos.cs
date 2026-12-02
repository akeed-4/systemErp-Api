namespace ERP.Core.DTOs.Shared;

public class StorageNamedValueDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public long Bytes { get; set; }
    public int Count { get; set; }
}

public class ServerDiskDto
{
    public string Drive { get; set; } = string.Empty;
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public long FreeBytes { get; set; }
    public decimal UsedPercent { get; set; }
    public long AppFolderBytes { get; set; }
    public long LocalArchiveBytes { get; set; }
    public long TempBytes { get; set; }
    public long DatabaseBytes { get; set; }
    public string? LastBackupAt { get; set; }
}

public class StorageDashboardDto
{
    public ServerDiskDto Server { get; set; } = new();
    public long DatabaseAttachmentBytes { get; set; }
    public long ArchiveBytes { get; set; }
    public long ExternalBytes { get; set; }
    public int ArchivedFiles { get; set; }
    public int TenantsUsingStorage { get; set; }
    public int TenantsNearLimit { get; set; }
    public int TenantsOverLimit { get; set; }
    public long GrowthTodayBytes { get; set; }
    public long GrowthMonthBytes { get; set; }
    public List<StorageProviderDto> Providers { get; set; } = new();
    public List<StorageNamedValueDto> ByTenant { get; set; } = new();
    public List<StorageNamedValueDto> ByModule { get; set; } = new();
    public List<StorageNamedValueDto> ByMonth { get; set; } = new();
    public List<StorageNamedValueDto> ByType { get; set; } = new();
}

public class TenantStorageDto
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public long? QuotaBytes { get; set; }
    public long UsedBytes { get; set; }
    public long ReservedBytes { get; set; }
    public long? RemainingBytes { get; set; }
    public decimal? UsedPercent { get; set; }
    public int FileCount { get; set; }
    public Guid? ProviderId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public bool ArchivingEnabled { get; set; }
    /// <summary>ok | monitor | notify | warn | full | unlimited</summary>
    public string Status { get; set; } = "ok";
}

public class UpdateTenantStorageRequest
{
    public long? QuotaBytes { get; set; }
    public bool Unlimited { get; set; }
    public Guid? ProviderId { get; set; }
    public bool ArchivingEnabled { get; set; } = true;
}

public class StorageProviderDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? Bucket { get; set; }
    public string? Region { get; set; }
    public bool HasCredentials { get; set; }
    public long? CapacityBytes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    public DateTime? LastTestAt { get; set; }
    public bool? LastTestOk { get; set; }
    public string? LastTestMessage { get; set; }
    public long UsedBytes { get; set; }
    public int FileCount { get; set; }
    public List<string> Tenants { get; set; } = new();
}

public class SaveStorageProviderRequest
{
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? Bucket { get; set; }
    public string? Region { get; set; }
    /// <summary>فارغ عند التعديل = إبقاء المفتاح الحالي.</summary>
    public string? AccessKey { get; set; }
    public string? SecretKey { get; set; }
    public long? CapacityBytes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public class StorageTestResultDto
{
    public bool Ok { get; set; }
    public bool CanWrite { get; set; }
    public bool CanRead { get; set; }
    public bool CanDelete { get; set; }
    public long LatencyMs { get; set; }
    public string? Message { get; set; }
}

public class StoredFileDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string OwnerType { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Checksum { get; set; } = string.Empty;
    public string StorageProvider { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string? UploadedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
    public string Health { get; set; } = "ok";
    public string? MoveTarget { get; set; }
    public string? MoveError { get; set; }
}

public class StoredFileQuery
{
    public Guid? TenantId { get; set; }
    public string? Search { get; set; }
    public string? FileType { get; set; }
    public string? OwnerType { get; set; }
    public string? Category { get; set; }
    public string? Provider { get; set; }
    public string? UploadedBy { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public long? MinSize { get; set; }
    public long? MaxSize { get; set; }
    /// <summary>active | deleted | all | failed_move | unhealthy</summary>
    public string? State { get; set; }
    /// <summary>date | size</summary>
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class StoragePageDto<T>
{
    public List<T> Items { get; set; } = new();
    public int Total { get; set; }
}

public class MoveFilesRequest
{
    public List<Guid> FileIds { get; set; } = new();
    /// <summary>نقل كل ملفات المزود المصدر (مع منشأة اختيارية) بدل قائمة.</summary>
    public string? FromProvider { get; set; }
    public Guid? TenantId { get; set; }
    public Guid TargetProviderId { get; set; }
}

public class StorageMoveStatusDto
{
    public int Pending { get; set; }
    public int Failed { get; set; }
    public List<StoredFileDto> FailedItems { get; set; } = new();
}

public class StorageLogDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string? TenantName { get; set; }
    public string Action { get; set; } = string.Empty;
    public Guid? FileId { get; set; }
    public string? FileName { get; set; }
    public long? Size { get; set; }
    public string? Provider { get; set; }
    public string? UserName { get; set; }
    public bool Success { get; set; }
    public string? Message { get; set; }
    public DateTime OccurredAt { get; set; }
}

public class StorageLogQuery
{
    public Guid? TenantId { get; set; }
    public string? Action { get; set; }
    public bool? Success { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool AlertsOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class StorageSettingsDto
{
    public int RetentionDays { get; set; }
    public int MonitorPercent { get; set; }
    public int NotifyPercent { get; set; }
    public int WarnPercent { get; set; }
    public int ServerAlertPercent { get; set; }
    public long? DefaultQuotaBytes { get; set; }
    public int MaxFileMb { get; set; }
    public string? LocalRootPath { get; set; }
}

public class StorageIntegrityReportDto
{
    public int Checked { get; set; }
    public int Missing { get; set; }
    public int Corrupt { get; set; }
    public int Orphans { get; set; }
    public int Indexed { get; set; }
}

/// <summary>استهلاك المنشأة الحالية لشاشاتها (تنبيه الاقتراب من الحد).</summary>
public class MyStorageUsageDto
{
    public long? QuotaBytes { get; set; }
    public long UsedBytes { get; set; }
    public decimal? UsedPercent { get; set; }
    public string Status { get; set; } = "ok";
    public bool CanUpload { get; set; } = true;
}

/// <summary>رابط تنزيل مؤقت موقّع.</summary>
public class StorageDownloadLinkDto
{
    public string Url { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
