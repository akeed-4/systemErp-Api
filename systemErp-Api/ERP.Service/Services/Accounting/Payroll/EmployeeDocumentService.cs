using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class EmployeeDocumentService : IEmployeeDocumentService
{
    private readonly ErpDbContext _db;
    public EmployeeDocumentService(ErpDbContext db) => _db = db;

    public async Task<List<EmployeeDocumentDto>> ListAsync(Guid employeeId, CancellationToken ct = default)
    {
        await EnsureEmployeeAsync(employeeId, ct);
        var documents = await _db.Set<EmployeeDocument>().AsNoTracking()
            .Where(d => d.EmployeeId == employeeId)
            .OrderBy(d => d.ExpiryDate).ThenBy(d => d.Name)
            .ToListAsync(ct);
        return documents.Select(Map).ToList();
    }

    public async Task<EmployeeDocumentDto> CreateAsync(Guid employeeId, EmployeeDocumentDto dto, CancellationToken ct = default)
    {
        await EnsureEmployeeAsync(employeeId, ct);
        Validate(dto);
        var document = new EmployeeDocument
        {
            EmployeeId = employeeId,
            Type = dto.Type.Trim(),
            Name = dto.Name.Trim(),
            Number = NullIfBlank(dto.Number),
            IssueDate = dto.IssueDate?.Date,
            ExpiryDate = dto.ExpiryDate?.Date,
            Issuer = NullIfBlank(dto.Issuer),
            Notes = NullIfBlank(dto.Notes),
        };
        _db.Add(document);
        await _db.SaveChangesAsync(ct);
        return Map(document);
    }

    public async Task<EmployeeDocumentDto> UpdateAsync(Guid employeeId, Guid id, EmployeeDocumentDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        var document = await _db.Set<EmployeeDocument>()
            .FirstOrDefaultAsync(d => d.Id == id && d.EmployeeId == employeeId, ct)
            ?? throw new NotFoundException(Messages.EmployeeDocumentNotFound);
        document.Type = dto.Type.Trim();
        document.Name = dto.Name.Trim();
        document.Number = NullIfBlank(dto.Number);
        document.IssueDate = dto.IssueDate?.Date;
        document.ExpiryDate = dto.ExpiryDate?.Date;
        document.Issuer = NullIfBlank(dto.Issuer);
        document.Notes = NullIfBlank(dto.Notes);
        await _db.SaveChangesAsync(ct);
        return Map(document);
    }

    public async Task DeleteAsync(Guid employeeId, Guid id, CancellationToken ct = default)
    {
        var document = await _db.Set<EmployeeDocument>()
            .FirstOrDefaultAsync(d => d.Id == id && d.EmployeeId == employeeId, ct)
            ?? throw new NotFoundException(Messages.EmployeeDocumentNotFound);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var attachments = await _db.Set<DocumentAttachment>().AsNoTracking()
            .Where(a => a.OwnerType == "employee_document" && a.OwnerId == id)
            .Select(a => new { a.Id, a.StorageProvider }).ToListAsync(ct);
        if (attachments.Any(a => a.StorageProvider != AttachmentStorageProviders.Database))
            throw new InvalidOperationException("حذف مرفقات مزود تخزين خارجي غير مدعوم بعد.");
        var attachmentIds = attachments.Select(a => a.Id).ToList();
        if (attachmentIds.Count > 0)
        {
            await _db.Set<DocumentAttachmentContent>().Where(c => attachmentIds.Contains(c.AttachmentId)).ExecuteDeleteAsync(ct);
            await _db.Set<DocumentAttachment>().Where(a => attachmentIds.Contains(a.Id)).ExecuteDeleteAsync(ct);
        }
        _db.Remove(document);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task EnsureEmployeeAsync(Guid employeeId, CancellationToken ct)
    {
        if (!await _db.Set<Employee>().AnyAsync(e => e.Id == employeeId, ct))
            throw new NotFoundException(Messages.LeaveEmployeeNotFound);
    }


    private static void Validate(EmployeeDocumentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Type) || dto.Type.Trim().Length > 80
            || string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length > 150
            || Exceeds(dto.Number, 100) || Exceeds(dto.Issuer, 150) || Exceeds(dto.Notes, 1000))
            throw new ValidationFailedException(Messages.EmployeeDocumentRequired);
        if (dto.IssueDate.HasValue && dto.ExpiryDate.HasValue && dto.ExpiryDate.Value.Date < dto.IssueDate.Value.Date)
            throw new ValidationFailedException(Messages.EmployeeDocumentDatesInvalid);
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool Exceeds(string? value, int maxLength) => value is not null && value.Trim().Length > maxLength;

    private static EmployeeDocumentDto Map(EmployeeDocument d) => new()
    {
        Id = d.Id, EmployeeId = d.EmployeeId, Type = d.Type, Name = d.Name, Number = d.Number,
        IssueDate = d.IssueDate, ExpiryDate = d.ExpiryDate, Issuer = d.Issuer, Notes = d.Notes,
    };
}
