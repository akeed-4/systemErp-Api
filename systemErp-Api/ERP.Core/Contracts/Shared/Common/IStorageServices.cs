using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Shared;

/// <summary>
/// حصة تخزين المنشأة الحالية: يحجز المساحة ذرّياً قبل الرفع (فلا يتجاوز رفعان متزامنان الحد)، ثم يثبّتها بعد الحفظ أو يلغيها عند الفشل.
/// العمليات المحاسبية لا تتأثر بامتلاء الحصة؛ يُمنع رفع الملفات الجديدة فقط.
/// </summary>
public interface IStorageQuotaService
{
    /// <summary>يحجز <paramref name="bytes"/> أو يرمي ValidationFailedException برسالة المطلوب والمتاح.</summary>
    Task<IStorageReservation> ReserveAsync(long bytes, CancellationToken ct = default);
    /// <summary>يُنقص الاستهلاك بعد حذف نهائي.</summary>
    Task ReleaseUsageAsync(Guid tenantId, long bytes, int files, CancellationToken ct = default);
    Task<MyStorageUsageDto> MyUsageAsync(CancellationToken ct = default);
}

/// <summary>حجز مساحة: <see cref="CommitAsync"/> بعد نجاح الحفظ؛ التخلص دون تثبيت يلغي الحجز.</summary>
public interface IStorageReservation : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}

/// <summary>يحلّ مزود التخزين بمعرّفه المحفوظ في سجل الملف، ومزود المنشأة للرفع الجديد.</summary>
public interface IStorageProviderRegistry
{
    Task<IAttachmentStorage> GetAsync(string provider, CancellationToken ct = default);
    /// <summary>مزود رفع ملفات المنشأة الحالية (مزودها، ثم الافتراضي، ثم قاعدة البيانات).</summary>
    Task<IAttachmentStorage> ForCurrentTenantAsync(CancellationToken ct = default);
    Task<StorageTestResultDto> TestAsync(Guid providerId, CancellationToken ct = default);
}

/// <summary>إدارة التخزين والأرشفة لمدير المنصة.</summary>
public interface IStorageAdminService
{
    Task<StorageDashboardDto> DashboardAsync(CancellationToken ct = default);
    Task<List<TenantStorageDto>> TenantsAsync(CancellationToken ct = default);
    Task<TenantStorageDto> UpdateTenantAsync(Guid tenantId, UpdateTenantStorageRequest request, CancellationToken ct = default);
    Task<List<StorageProviderDto>> ProvidersAsync(CancellationToken ct = default);
    Task<StorageProviderDto> SaveProviderAsync(Guid? id, SaveStorageProviderRequest request, CancellationToken ct = default);
    Task DeleteProviderAsync(Guid id, CancellationToken ct = default);
    Task<StorageTestResultDto> TestProviderAsync(Guid id, CancellationToken ct = default);
    Task<StoragePageDto<StoredFileDto>> FilesAsync(StoredFileQuery query, CancellationToken ct = default);
    Task<StoredFileDto> FileAsync(Guid id, CancellationToken ct = default);
    Task<DocumentAttachmentFileDto> DownloadAsync(Guid id, CancellationToken ct = default);
    Task<StorageDownloadLinkDto> CreateLinkAsync(Guid id, CancellationToken ct = default);
    Task<DocumentAttachmentFileDto> DownloadByLinkAsync(string token, CancellationToken ct = default);
    Task DeleteFileAsync(Guid id, bool permanent, CancellationToken ct = default);
    Task RestoreFileAsync(Guid id, CancellationToken ct = default);
    Task<int> QueueMoveAsync(MoveFilesRequest request, CancellationToken ct = default);
    Task<StorageMoveStatusDto> MoveStatusAsync(CancellationToken ct = default);
    Task<int> RetryFailedMovesAsync(CancellationToken ct = default);
    Task<StoragePageDto<StorageLogDto>> LogsAsync(StorageLogQuery query, CancellationToken ct = default);
    Task<StorageSettingsDto> SettingsAsync(CancellationToken ct = default);
    Task<StorageSettingsDto> SaveSettingsAsync(StorageSettingsDto request, CancellationToken ct = default);
    /// <summary>يفهرس مرفقات كل المنشآت (القائمة قبل الوحدة) ويعيد حساب الاستهلاك، ويفحص سلامة الملفات بالبصمة.</summary>
    Task<StorageIntegrityReportDto> ReindexAndVerifyAsync(Guid? tenantId, bool verifyContent, CancellationToken ct = default);
}

/// <summary>أعمال الخلفية: نقل الملفات المعلّقة، الحذف النهائي بعد الاحتفاظ، تنبيه مساحة الخادم.</summary>
public interface IStorageMaintenanceService
{
    Task<int> ProcessMovesAsync(int batch, CancellationToken ct = default);
    Task<int> PurgeExpiredAsync(CancellationToken ct = default);
    Task CheckServerAsync(CancellationToken ct = default);
}
