using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;
using ERP.Core.Models.Accounting.Projects;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>المرفقات المشتركة للمشاريع المحاسبية؛ يعتمد الوصول على صلاحيات المشاريع لا على صلاحيات المقاولات.</summary>
public sealed class ProjectAttachmentOwner : IAttachmentOwner
{
    private readonly ErpDbContext _db;
    private readonly IPermissionService _permissions;

    public ProjectAttachmentOwner(ErpDbContext db, IPermissionService permissions) { _db = db; _permissions = permissions; }

    public string OwnerType => "project";
    public string Module => PlatformModules.Accounting;
    public string ScreenId => PermissionCatalog.ProjectsScreenId;
    public IReadOnlyCollection<string> Categories { get; } = DocumentAttachmentCategories.All;
    public int MaxPerOwner => 100;
    public long MaxBytes => DocumentAttachmentService.MaxUploadBytes;

    public async Task<AttachmentOwnerAccess> ResolveAsync(Guid ownerId, CancellationToken ct = default)
    {
        var project = await _db.Set<Project>().AsNoTracking()
            .Where(p => p.Id == ownerId)
            .Select(p => new { p.ProjectNumber, p.Status })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Project not found.");
        var open = project.Status is not (ProjectStatuses.Closed or ProjectStatuses.Cancelled);
        var hasInvoice = await _db.Set<ProjectInvoiceLink>().AnyAsync(i => i.ProjectId == ownerId, ct);
        return new AttachmentOwnerAccess(nameof(Project), project.ProjectNumber,
            open && await _permissions.HasPermissionAsync(PermissionCatalog.ProjectsScreenId, ScreenAction.Edit, ct),
            open && !hasInvoice && await _permissions.HasPermissionAsync(PermissionCatalog.ProjectsScreenId, ScreenAction.Delete, ct));
    }
}
