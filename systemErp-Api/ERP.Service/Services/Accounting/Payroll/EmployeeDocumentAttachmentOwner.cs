using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>مرفقات الوثائق الرسمية للموظف عبر نظام المرفقات المشترك، مع فرض صلاحية شاشة الموارد البشرية.</summary>
public sealed class EmployeeDocumentAttachmentOwner : IAttachmentOwner
{
    private readonly ErpDbContext _db;
    private readonly IPermissionService _permissions;

    public EmployeeDocumentAttachmentOwner(ErpDbContext db, IPermissionService permissions)
    {
        _db = db; _permissions = permissions;
    }

    public string OwnerType => "employee_document";
    public string Module => PlatformModules.Hr;
    public string ScreenId => "hr";
    public IReadOnlyCollection<string> Categories { get; } = new[] { DocumentAttachmentCategories.Document, DocumentAttachmentCategories.Other };
    public int MaxPerOwner => 10;
    public long MaxBytes => 5 * 1024 * 1024;

    public async Task<AttachmentOwnerAccess> ResolveAsync(Guid ownerId, CancellationToken ct = default)
    {
        var document = await _db.Set<EmployeeDocument>().AsNoTracking()
            .Where(d => d.Id == ownerId)
            .Select(d => new { d.Name, d.EmployeeId })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException(Messages.EmployeeDocumentNotFound);
        var canEdit = await _permissions.HasPermissionAsync(ScreenId, ScreenAction.Edit, ct);
        return new AttachmentOwnerAccess(nameof(EmployeeDocument), document.Name, canEdit, canEdit);
    }
}
