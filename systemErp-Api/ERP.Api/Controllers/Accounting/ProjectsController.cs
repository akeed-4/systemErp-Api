using DevExtreme.AspNet.Data;
using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting.Projects;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting.Projects;
using ERP.Core.DTOs.Shared;
using ERP.Core.Models.Shared;
using ERP.Service.Services.Shared;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

[Route("api/v1/projects"), RequireScreen(PermissionCatalog.ProjectsScreenId), RequireModule(PlatformModules.Projects), ScopedRecord(ScopedRecordTypes.ProjectKey)]
public sealed class ProjectsController : ErpControllerBase
{
    private readonly IProjectService _projects;
    private readonly IPermissionService _permissions;
    public ProjectsController(IProjectService projects, IPermissionService permissions) { _projects = projects; _permissions = permissions; }

    [HttpGet("load"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Load(DataSourceLoadOptions options, CancellationToken ct) => Ok(await _projects.LoadAsync(options, ct));
    [HttpGet("{id:guid}"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Success(await _projects.GetAsync(id, ct));
    [HttpPost, RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.Create)]
    public async Task<IActionResult> Create([FromBody] SaveProjectDto dto, CancellationToken ct)
    {
        var row = await _projects.CreateAsync(dto, ct);
        return Created($"{Request.Path}/{row.Id}", ApiResponse<ProjectDto>.Ok(row).WithStatus(201));
    }
    [HttpPut("{id:guid}"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.Edit)]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveProjectDto dto, CancellationToken ct) => Success(await _projects.UpdateAsync(id, dto, ct));
    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetProjectStatusDto dto, CancellationToken ct)
    {
        var action = dto.Status?.Trim().ToLowerInvariant() switch
        {
            "active" => ScreenAction.Reopen, "suspended" => ScreenAction.Edit, "closed" => ScreenAction.Close,
            "cancelled" => ScreenAction.Cancel, _ => ScreenAction.Edit,
        };
        if (!await _permissions.HasPermissionAsync(PermissionCatalog.ProjectsScreenId, action, ct)) throw new ForbiddenException();
        return Success(await _projects.SetStatusAsync(id, dto.Status ?? string.Empty, ct));
    }

    [HttpGet("{id:guid}/items"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Items(Guid id, CancellationToken ct) => Success(await _projects.ItemsAsync(id, ct));
    [HttpPut("{id:guid}/items"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.Edit)]
    public async Task<IActionResult> SaveItems(Guid id, [FromBody] List<SaveProjectItemDto> dto, CancellationToken ct) => Success(await _projects.SaveItemsAsync(id, dto, ct));

    [HttpGet("{id:guid}/financial-settings"), RequireScreen(PermissionCatalog.ProjectFinancialSettingsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Settings(Guid id, CancellationToken ct) => Success(await _projects.SettingsAsync(id, ct));
    [HttpPut("{id:guid}/financial-settings"), RequireScreen(PermissionCatalog.ProjectFinancialSettingsScreenId, ScreenAction.Edit)]
    public async Task<IActionResult> SaveSettings(Guid id, [FromBody] SaveProjectFinancialSettingsDto dto, CancellationToken ct) => Success(await _projects.SaveSettingsAsync(id, dto, ct));

    [HttpGet("{id:guid}/advances"), RequireScreen(PermissionCatalog.ProjectAdvancesScreenId, ScreenAction.View)]
    public async Task<IActionResult> Advances(Guid id, CancellationToken ct) => Success(await _projects.AdvancesAsync(id, ct));
    [HttpPost("{id:guid}/advances"), RequireScreen(PermissionCatalog.ProjectAdvancesScreenId, ScreenAction.Create)]
    public async Task<IActionResult> CreateAdvance(Guid id, [FromBody] SaveProjectAdvanceDto dto, CancellationToken ct) => Success(await _projects.CreateAdvanceAsync(id, dto, ct));
    /// <summary>فوترة الدفعة المقدمة (فاتورة بيع مرحّلة)؛ صلاحية الترحيل.</summary>
    [HttpPost("{id:guid}/advances/{advanceId:guid}/invoice"), RequireScreen(PermissionCatalog.ProjectAdvancesScreenId, ScreenAction.Post)]
    public async Task<IActionResult> InvoiceAdvance(Guid id, Guid advanceId, [FromBody] ProjectInvoiceRequestDto? dto, CancellationToken ct)
        => Success(await _projects.InvoiceAdvanceAsync(id, advanceId, dto ?? new ProjectInvoiceRequestDto(), ct));
    [HttpPost("{id:guid}/advances/{advanceId:guid}/cancel"), RequireScreen(PermissionCatalog.ProjectAdvancesScreenId, ScreenAction.Cancel)]
    public async Task<IActionResult> CancelAdvance(Guid id, Guid advanceId, CancellationToken ct) => Success(await _projects.CancelAdvanceAsync(id, advanceId, ct));

    /// <summary>مستخلصات كل المشاريع (شاشة «المستخلصات» العامة).</summary>
    [HttpGet("certificates"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.View)]
    public async Task<IActionResult> AllCertificates(CancellationToken ct) => Success(await _projects.AllCertificatesAsync(ct));
    [HttpGet("{id:guid}/certificates"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.View)]
    public async Task<IActionResult> Certificates(Guid id, CancellationToken ct) => Success(await _projects.CertificatesAsync(id, ct));
    [HttpGet("{id:guid}/certificates/{certificateId:guid}"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.View)]
    public async Task<IActionResult> Certificate(Guid id, Guid certificateId, CancellationToken ct) => Success(await _projects.GetCertificateAsync(id, certificateId, ct));
    [HttpPost("{id:guid}/certificates"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.Create)]
    public async Task<IActionResult> CreateCertificate(Guid id, [FromBody] SaveCertificateDto dto, CancellationToken ct) => Success(await _projects.CreateCertificateAsync(id, dto, ct));
    [HttpPut("{id:guid}/certificates/{certificateId:guid}"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.Edit)]
    public async Task<IActionResult> UpdateCertificate(Guid id, Guid certificateId, [FromBody] SaveCertificateDto dto, CancellationToken ct) => Success(await _projects.UpdateCertificateAsync(id, certificateId, dto, ct));
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/submit"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.Submit)]
    public async Task<IActionResult> Submit(Guid id, Guid certificateId, CancellationToken ct) => Success(await _projects.SubmitCertificateAsync(id, certificateId, ct));
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/review"), RequireScreen(PermissionCatalog.ProjectCertificateApprovalScreenId, ScreenAction.Review)]
    public async Task<IActionResult> Review(Guid id, Guid certificateId, CancellationToken ct) => Success(await _projects.ReviewCertificateAsync(id, certificateId, ct));
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/return"), RequireScreen(PermissionCatalog.ProjectCertificateApprovalScreenId, ScreenAction.Review)]
    public async Task<IActionResult> Return(Guid id, Guid certificateId, [FromBody] CertificateActionDto dto, CancellationToken ct) => Success(await _projects.ReturnCertificateAsync(id, certificateId, dto, ct));
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/approve"), RequireScreen(PermissionCatalog.ProjectCertificateApprovalScreenId, ScreenAction.Approve)]
    public async Task<IActionResult> Approve(Guid id, Guid certificateId, CancellationToken ct) => Success(await _projects.ApproveCertificateAsync(id, certificateId, ct));
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/reject"), RequireScreen(PermissionCatalog.ProjectCertificateApprovalScreenId, ScreenAction.Reject)]
    public async Task<IActionResult> Reject(Guid id, Guid certificateId, [FromBody] CertificateActionDto dto, CancellationToken ct) => Success(await _projects.RejectCertificateAsync(id, certificateId, dto, ct));
    /// <summary>فوترة المستخلص المعتمد وقيد استرداد الدفعة المقدمة؛ صلاحية الترحيل على المستخلصات.</summary>
    [HttpPost("{id:guid}/certificates/{certificateId:guid}/invoice"), RequireScreen(PermissionCatalog.ProjectCertificatesScreenId, ScreenAction.Post)]
    public async Task<IActionResult> InvoiceCertificate(Guid id, Guid certificateId, [FromBody] ProjectInvoiceRequestDto? dto, CancellationToken ct)
        => Success(await _projects.InvoiceCertificateAsync(id, certificateId, dto ?? new ProjectInvoiceRequestDto(), ct));

    [HttpGet("{id:guid}/invoices"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Invoices(Guid id, CancellationToken ct) => Success(await _projects.InvoicesAsync(id, ct));
    [HttpGet("{id:guid}/collections"), RequireScreen(PermissionCatalog.ProjectsScreenId, ScreenAction.View)]
    public async Task<IActionResult> Collections(Guid id, CancellationToken ct) => Success(await _projects.CollectionsAsync(id, ct));
    [HttpGet("{id:guid}/retention-settlements"), RequireScreen(PermissionCatalog.ProjectRetentionScreenId, ScreenAction.View)]
    public async Task<IActionResult> RetentionSettlements(Guid id, CancellationToken ct) => Success(await _projects.RetentionSettlementsAsync(id, ct));
    /// <summary>الإفراج عن المحتجزات بقيد يعيدها لذمة العميل؛ صلاحية الترحيل على الضمانات.</summary>
    [HttpPost("{id:guid}/retention-settlements"), RequireScreen(PermissionCatalog.ProjectRetentionScreenId, ScreenAction.Post)]
    public async Task<IActionResult> ReleaseRetention(Guid id, [FromBody] ReleaseProjectRetentionDto dto, CancellationToken ct)
        => Success(await _projects.ReleaseRetentionAsync(id, dto, ct));
}
