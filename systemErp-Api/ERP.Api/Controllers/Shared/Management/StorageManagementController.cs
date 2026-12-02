using ERP.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Shared;

/// <summary>
/// إدارة التخزين والأرشفة لمدير المنصة (RequirePlatformAdmin: القراءة بصلاحية العرض والتعديل بصلاحية الإدارة): المراقبة، حصص المنشآت،
/// المزودون، الملفات، النقل، السجل، والإعدادات. مفاتيح المزودين لا تُعاد أبداً.
/// </summary>
[Route("api/v1/platform/storage"), RequirePlatformAdmin]
public class StorageManagementController : ErpControllerBase
{
    private readonly IStorageAdminService _storage;
    public StorageManagementController(IStorageAdminService storage) => _storage = storage;

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct) => Success(await _storage.DashboardAsync(ct));

    [HttpGet("tenants")]
    public async Task<IActionResult> Tenants(CancellationToken ct) => Success(await _storage.TenantsAsync(ct));

    [HttpPut("tenants/{tenantId:guid}")]
    public async Task<IActionResult> UpdateTenant(Guid tenantId, [FromBody] UpdateTenantStorageRequest request, CancellationToken ct)
        => Success(await _storage.UpdateTenantAsync(tenantId, request, ct), Messages.UpdatedSuccessfully);

    [HttpGet("providers")]
    public async Task<IActionResult> Providers(CancellationToken ct) => Success(await _storage.ProvidersAsync(ct));

    [HttpPost("providers")]
    public async Task<IActionResult> CreateProvider([FromBody] SaveStorageProviderRequest request, CancellationToken ct)
        => Success(await _storage.SaveProviderAsync(null, request, ct), Messages.CreatedSuccessfully);

    [HttpPut("providers/{id:guid}")]
    public async Task<IActionResult> UpdateProvider(Guid id, [FromBody] SaveStorageProviderRequest request, CancellationToken ct)
        => Success(await _storage.SaveProviderAsync(id, request, ct), Messages.UpdatedSuccessfully);

    [HttpDelete("providers/{id:guid}")]
    public async Task<IActionResult> DeleteProvider(Guid id, CancellationToken ct)
    {
        await _storage.DeleteProviderAsync(id, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    [HttpPost("providers/{id:guid}/test")]
    public async Task<IActionResult> TestProvider(Guid id, CancellationToken ct) => Success(await _storage.TestProviderAsync(id, ct));

    [HttpGet("files")]
    public async Task<IActionResult> Files([FromQuery] StoredFileQuery query, CancellationToken ct) => Success(await _storage.FilesAsync(query, ct));

    [HttpGet("files/{id:guid}")]
    public async Task<IActionResult> GetFile(Guid id, CancellationToken ct) => Success(await _storage.FileAsync(id, ct));

    [HttpGet("files/{id:guid}/content")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var file = await _storage.DownloadAsync(id, ct);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("files/{id:guid}/link")]
    public async Task<IActionResult> Link(Guid id, CancellationToken ct) => Success(await _storage.CreateLinkAsync(id, ct));

    [HttpDelete("files/{id:guid}")]
    public async Task<IActionResult> DeleteFile(Guid id, [FromQuery] bool permanent, CancellationToken ct)
    {
        await _storage.DeleteFileAsync(id, permanent, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    [HttpPost("files/{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
    {
        await _storage.RestoreFileAsync(id, ct);
        return Success(Messages.UpdatedSuccessfully);
    }

    [HttpPost("moves")]
    public async Task<IActionResult> Move([FromBody] MoveFilesRequest request, CancellationToken ct) => Success(await _storage.QueueMoveAsync(request, ct));

    [HttpGet("moves")]
    public async Task<IActionResult> MoveStatus(CancellationToken ct) => Success(await _storage.MoveStatusAsync(ct));

    [HttpPost("moves/retry")]
    public async Task<IActionResult> RetryMoves(CancellationToken ct) => Success(await _storage.RetryFailedMovesAsync(ct));

    [HttpGet("logs")]
    public async Task<IActionResult> Logs([FromQuery] StorageLogQuery query, CancellationToken ct) => Success(await _storage.LogsAsync(query, ct));

    [HttpGet("settings")]
    public async Task<IActionResult> Settings(CancellationToken ct) => Success(await _storage.SettingsAsync(ct));

    [HttpPut("settings")]
    public async Task<IActionResult> SaveSettings([FromBody] StorageSettingsDto request, CancellationToken ct)
        => Success(await _storage.SaveSettingsAsync(request, ct), Messages.UpdatedSuccessfully);

    /// <summary>فهرسة مرفقات المنشآت السابقة وإعادة حساب الاستهلاك، مع فحص السلامة بالبصمة اختيارياً.</summary>
    [HttpPost("reindex")]
    public async Task<IActionResult> Reindex([FromQuery] Guid? tenantId, [FromQuery] bool verify, CancellationToken ct)
        => Success(await _storage.ReindexAndVerifyAsync(tenantId, verify, ct));
}

/// <summary>رابط تنزيل مؤقت موقّع (10 دقائق) يصدره مدير المنصة للمعاينة؛ الرمز مشفّر ومحدد بملف ووقت.</summary>
[Route("api/v1/storage-links"), AllowAnonymous]
public class StorageLinksController : ErpControllerBase
{
    private readonly IStorageAdminService _storage;
    public StorageLinksController(IStorageAdminService storage) => _storage = storage;

    [HttpGet("{token}")]
    public async Task<IActionResult> Get(string token, CancellationToken ct)
    {
        var file = await _storage.DownloadByLinkAsync(token, ct);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(file.Content, file.ContentType, file.FileName);
    }
}
