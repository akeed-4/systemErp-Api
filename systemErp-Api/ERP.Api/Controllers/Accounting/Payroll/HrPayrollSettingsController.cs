using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>إعدادات احتساب أجر الساعة والعمل الإضافي المؤرخة للموارد البشرية.</summary>
[Route("api/v1/hr/settings"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class HrPayrollSettingsController : ErpControllerBase
{
    private readonly IHrPayrollSettingsService _settings;

    public HrPayrollSettingsController(IHrPayrollSettingsService settings) => _settings = settings;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
        => Success(await _settings.ListAsync(ct));

    [HttpPost, RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> Create([FromBody] HrPayrollSettingsInputDto request, CancellationToken ct)
        => Success(await _settings.CreateAsync(request, ct), Messages.HrPayrollSettingsSaved);
}
