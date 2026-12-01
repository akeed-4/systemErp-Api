using ERP.Core.Contracts.Shared;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared.Enums;
using ERP.Core.Models.Shared.Identity;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>أرشفة مستندات سندات القبض: PDF أو صورة مرتبطة بالسند، بعد حفظه وعلى شاشة السندات بصلاحيات العرض والإضافة والحذف.</summary>
public sealed class VoucherReceiptAttachmentOwner : IAttachmentOwner
{
    public const string Type = "voucher_receipt";
    private readonly ErpDbContext _db;
    private readonly IPermissionService _permissions;

    public VoucherReceiptAttachmentOwner(ErpDbContext db, IPermissionService permissions)
    {
        _db = db;
        _permissions = permissions;
    }

    public string OwnerType => Type;
    public string Module => PlatformModules.Accounting;
    public string ScreenId => "vouchers";
    public IReadOnlyCollection<string> Categories { get; } =
        new[] { DocumentAttachmentCategories.Document, DocumentAttachmentCategories.Photo, DocumentAttachmentCategories.Signature, DocumentAttachmentCategories.Other };
    public int MaxPerOwner => 30;
    public long MaxBytes => DocumentAttachmentService.MaxUploadBytes;

    public async Task<AttachmentOwnerAccess> ResolveAsync(Guid ownerId, CancellationToken ct = default)
    {
        var voucher = await _db.Set<Voucher>().AsNoTracking()
            .Where(v => v.Id == ownerId)
            .Select(v => new { v.VoucherNumber, v.Type })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(Messages.VoucherNotFound);
        if (voucher.Type != VoucherType.Receipt)
            throw new ForbiddenException("أرشفة المستندات متاحة لسندات القبض فقط.");

        return new AttachmentOwnerAccess(
            nameof(Voucher),
            voucher.VoucherNumber,
            await _permissions.HasPermissionAsync(ScreenId, ScreenAction.Edit, ct),
            await _permissions.HasPermissionAsync(ScreenId, ScreenAction.Delete, ct));
    }
}
