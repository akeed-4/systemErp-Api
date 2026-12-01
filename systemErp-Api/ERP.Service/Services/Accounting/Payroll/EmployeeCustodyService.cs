using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class EmployeeCustodyService : IEmployeeCustodyService
{
    private readonly ErpDbContext _db;
    public EmployeeCustodyService(ErpDbContext db) => _db = db;

    public async Task<List<EmployeeCustodyDto>> ListAsync(Guid employeeId, CancellationToken ct = default)
    {
        await EnsureEmployeeAsync(employeeId, ct);
        var records = await _db.Set<EmployeeCustody>().AsNoTracking()
            .Where(c => c.EmployeeId == employeeId)
            .OrderByDescending(c => c.IssuedAt).ThenByDescending(c => c.CreatedAt)
            .ToListAsync(ct);
        return records.Select(Map).ToList();
    }

    public async Task<EmployeeCustodyDto> IssueAsync(Guid employeeId, EmployeeCustodyIssueDto dto, CancellationToken ct = default)
    {
        var employee = await _db.Set<Employee>().FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new NotFoundException(Messages.LeaveEmployeeNotFound);
        if (employee.Status != EmployeeStatuses.Active)
            throw new ValidationFailedException(Messages.EmployeeCustodyEmployeeInactive);

        var type = dto.Type?.Trim() ?? string.Empty;
        var name = dto.Name?.Trim() ?? string.Empty;
        var serialNumber = NullIfBlank(dto.SerialNumber);
        var condition = NullIfBlank(dto.ConditionAtIssue);
        var notes = NullIfBlank(dto.Notes);
        if (type.Length == 0 || type.Length > 80 || name.Length == 0 || name.Length > 150
            || dto.IssuedAt == default || Exceeds(serialNumber, 100)
            || Exceeds(condition, 300) || Exceeds(notes, 1000))
            throw new ValidationFailedException(Messages.EmployeeCustodyInvalid);
        if (dto.IssuedAt.Date > SaudiTime.Today)
            throw new ValidationFailedException(Messages.EmployeeCustodyInvalid);
        if (serialNumber != null && await _db.Set<EmployeeCustody>().AnyAsync(c =>
                c.SerialNumber == serialNumber && c.Status == EmployeeCustodyStatuses.Active, ct))
            throw new ConflictException(Messages.EmployeeCustodySerialInUse);

        var custody = new EmployeeCustody
        {
            EmployeeId = employeeId,
            Type = type,
            Name = name,
            SerialNumber = serialNumber,
            IssuedAt = dto.IssuedAt.Date,
            ConditionAtIssue = condition,
            Notes = notes,
            Status = EmployeeCustodyStatuses.Active,
        };
        _db.Add(custody);
        await _db.SaveChangesAsync(ct);
        return Map(custody);
    }

    public async Task<EmployeeCustodyDto> ReturnAsync(Guid employeeId, Guid custodyId, EmployeeCustodyReturnDto dto, CancellationToken ct = default)
    {
        var custody = await _db.Set<EmployeeCustody>()
            .FirstOrDefaultAsync(c => c.Id == custodyId && c.EmployeeId == employeeId, ct)
            ?? throw new NotFoundException(Messages.EmployeeCustodyNotFound);
        if (custody.Status != EmployeeCustodyStatuses.Active)
            throw new ConflictException(Messages.EmployeeCustodyAlreadyReturned);
        var condition = NullIfBlank(dto.ConditionAtReturn);
        if (dto.ReturnedAt == default || dto.ReturnedAt.Date < custody.IssuedAt.Date
            || dto.ReturnedAt.Date > SaudiTime.Today || Exceeds(condition, 300))
            throw new ValidationFailedException(Messages.EmployeeCustodyInvalid);
        custody.ReturnedAt = dto.ReturnedAt.Date;
        custody.ConditionAtReturn = condition;
        custody.Status = EmployeeCustodyStatuses.Returned;
        await _db.SaveChangesAsync(ct);
        return Map(custody);
    }

    private async Task EnsureEmployeeAsync(Guid employeeId, CancellationToken ct)
    {
        if (!await _db.Set<Employee>().AnyAsync(e => e.Id == employeeId, ct))
            throw new NotFoundException(Messages.LeaveEmployeeNotFound);
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool Exceeds(string? value, int maxLength) => value is not null && value.Length > maxLength;

    private static EmployeeCustodyDto Map(EmployeeCustody c) => new()
    {
        Id = c.Id,
        EmployeeId = c.EmployeeId,
        Type = c.Type,
        Name = c.Name,
        SerialNumber = c.SerialNumber,
        IssuedAt = c.IssuedAt,
        ConditionAtIssue = c.ConditionAtIssue,
        ReturnedAt = c.ReturnedAt,
        ConditionAtReturn = c.ConditionAtReturn,
        Notes = c.Notes,
        Status = c.Status,
    };
}
