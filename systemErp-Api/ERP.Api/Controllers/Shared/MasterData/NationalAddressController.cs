using ERP.Api.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Shared;

/// <summary>
/// العنوان الوطني للمنشأة الحالية عبر الخادم (مفتاح سبل لا يغادر الخادم). أي مستخدم مسجّل يستعلم (عناوين العملاء والفواتير والتسليم)،
/// والتفعيل بصلاحية إعدادات المحاسبة. فشل سبل يعود 200 بحالته (unavailable/throttled/quota_exceeded/disabled) لا خطأً.
/// </summary>
[Route("api/v1/national-address")]
public class NationalAddressController : ErpControllerBase
{
    private readonly INationalAddressService _service;
    public NationalAddressController(INationalAddressService service) => _service = service;

    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken ct) => Success(await _service.StatusAsync(ct));

    [HttpPut("settings"), RequireScreen("accounting-settings", ScreenAction.Edit)]
    public async Task<IActionResult> Settings([FromBody] NationalAddressTenantSettingsRequestDto dto, CancellationToken ct)
        => Success(await _service.SetEnabledAsync(dto.Enabled, ct), Messages.UpdatedSuccessfully);

    [HttpPost("verify")]
    public async Task<IActionResult> Verify([FromBody] NationalAddressVerifyRequestDto dto, CancellationToken ct) => Success(await _service.VerifyAsync(dto, ct));

    [HttpPost("search")]
    public async Task<IActionResult> Search([FromBody] NationalAddressSearchRequestDto dto, CancellationToken ct) => Success(await _service.SearchAsync(dto, ct));

    [HttpPost("geocode")]
    public async Task<IActionResult> Geocode([FromBody] NationalAddressGeocodeRequestDto dto, CancellationToken ct) => Success(await _service.GeocodeAsync(dto, ct));

    /// <summary>بلا توصيف رسمي منشور من سبل بعد: يعيد not_supported دون اتصال.</summary>
    [HttpGet("short-address/{code}")]
    public IActionResult ShortAddress(string code) => Success(_service.LookupShortAddress(code));
}

/// <summary>لوحة العنوان الوطني لمدير المنصة (القراءة بصلاحية العرض، والتعديل والاختبار بصلاحية الإدارة).</summary>
[Route("api/v1/platform/national-address"), RequirePlatformAdmin]
public class PlatformNationalAddressController : ErpControllerBase
{
    private readonly IPlatformNationalAddressService _platform;
    public PlatformNationalAddressController(IPlatformNationalAddressService platform) => _platform = platform;

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct) => Success(await _platform.OverviewAsync(ct));

    [HttpPut("settings")]
    public async Task<IActionResult> Settings([FromBody] NationalAddressPlatformSettingsRequestDto dto, CancellationToken ct)
        => Success(await _platform.UpdateSettingsAsync(dto, ct), Messages.UpdatedSuccessfully);

    [HttpGet("tenants")]
    public async Task<IActionResult> Tenants([FromQuery] string? month, CancellationToken ct) => Success(await _platform.TenantsAsync(month, ct));

    [HttpPut("tenants/{tenantId:guid}")]
    public async Task<IActionResult> UpdateTenant(Guid tenantId, [FromBody] NationalAddressTenantQuotaRequestDto dto, CancellationToken ct)
        => Success(await _platform.UpdateTenantAsync(tenantId, dto, ct), Messages.UpdatedSuccessfully);

    [HttpPost("test")]
    public async Task<IActionResult> Test([FromBody] NationalAddressVerifyRequestDto dto, CancellationToken ct) => Success(await _platform.TestAsync(dto, ct));
}
