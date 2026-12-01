using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class EmployeeVehicleService : IEmployeeVehicleService
{
    private const decimal MaxOdometer = 999_999_999.9m;
    private readonly ErpDbContext _db;
    public EmployeeVehicleService(ErpDbContext db) => _db = db;

    public async Task<List<EmployeeVehicleAssignmentDto>> ListAsync(Guid employeeId, CancellationToken ct = default)
    {
        await EnsureEmployeeAsync(employeeId, ct);
        var records = await _db.Set<EmployeeVehicleAssignment>().AsNoTracking()
            .Where(v => v.EmployeeId == employeeId)
            .OrderByDescending(v => v.AssignedAt).ThenByDescending(v => v.CreatedAt)
            .ToListAsync(ct);
        return records.Select(Map).ToList();
    }

    public async Task<EmployeeVehicleAssignmentDto> AssignAsync(Guid employeeId, EmployeeVehicleAssignmentInputDto dto, CancellationToken ct = default)
    {
        var employee = await _db.Set<Employee>().FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new NotFoundException(Messages.LeaveEmployeeNotFound);
        if (employee.Status != EmployeeStatuses.Active)
            throw new ValidationFailedException(Messages.EmployeeVehicleEmployeeInactive);

        var plate = NormalizePlate(dto.PlateNumber);
        var vin = NullIfBlank(dto.Vin)?.ToUpperInvariant();
        var make = dto.Make?.Trim() ?? string.Empty;
        var model = dto.Model?.Trim() ?? string.Empty;
        var notes = NullIfBlank(dto.Notes);
        if (plate.Length == 0 || plate.Length > 20 || make.Length == 0 || make.Length > 100
            || model.Length == 0 || model.Length > 100
            || (vin != null && !IsValidVin(vin))
            || (dto.Year.HasValue && (dto.Year.Value < 1886 || dto.Year.Value > SaudiTime.Today.Year + 1))
            || dto.AssignedAt == default || dto.AssignedAt.Date > SaudiTime.Today
            || dto.OdometerAtAssignment is < 0 or > MaxOdometer
            || Exceeds(notes, 1000))
            throw new ValidationFailedException(Messages.EmployeeVehicleInvalid);

        if (await _db.Set<EmployeeVehicleAssignment>().AnyAsync(v => v.ReturnedAt == null
                && (v.EmployeeId == employeeId || v.PlateNumber == plate), ct))
            throw new ConflictException(Messages.EmployeeVehicleAlreadyAssigned);

        var assignment = new EmployeeVehicleAssignment
        {
            EmployeeId = employeeId,
            PlateNumber = plate,
            Vin = vin,
            Make = make,
            Model = model,
            Year = dto.Year,
            RegistrationExpiryDate = dto.RegistrationExpiryDate?.Date,
            InsuranceExpiryDate = dto.InsuranceExpiryDate?.Date,
            AssignedAt = dto.AssignedAt.Date,
            OdometerAtAssignment = dto.OdometerAtAssignment,
            Notes = notes,
        };
        _db.Add(assignment);
        await _db.SaveChangesAsync(ct);
        return Map(assignment);
    }

    public async Task<EmployeeVehicleAssignmentDto> ReturnAsync(Guid employeeId, Guid assignmentId, EmployeeVehicleReturnDto dto, CancellationToken ct = default)
    {
        var assignment = await _db.Set<EmployeeVehicleAssignment>()
            .FirstOrDefaultAsync(v => v.Id == assignmentId && v.EmployeeId == employeeId, ct)
            ?? throw new NotFoundException(Messages.EmployeeVehicleNotFound);
        if (assignment.ReturnedAt.HasValue)
            throw new ConflictException(Messages.EmployeeVehicleAlreadyReturned);
        if (dto.ReturnedAt == default || dto.ReturnedAt.Date < assignment.AssignedAt.Date
            || dto.ReturnedAt.Date > SaudiTime.Today
            || dto.OdometerAtReturn < assignment.OdometerAtAssignment
            || dto.OdometerAtReturn > MaxOdometer)
            throw new ValidationFailedException(Messages.EmployeeVehicleInvalid);

        assignment.ReturnedAt = dto.ReturnedAt.Date;
        assignment.OdometerAtReturn = dto.OdometerAtReturn;
        await _db.SaveChangesAsync(ct);
        return Map(assignment);
    }

    private async Task EnsureEmployeeAsync(Guid employeeId, CancellationToken ct)
    {
        if (!await _db.Set<Employee>().AnyAsync(e => e.Id == employeeId, ct))
            throw new NotFoundException(Messages.LeaveEmployeeNotFound);
    }

    private static string NormalizePlate(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Replace(" ", string.Empty).Trim().ToUpperInvariant();

    private static bool IsValidVin(string value)
        => value.Length == 17 && value.All(char.IsAsciiLetterOrDigit)
            && !value.Contains('I') && !value.Contains('O') && !value.Contains('Q');

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool Exceeds(string? value, int maxLength) => value is not null && value.Length > maxLength;

    private static EmployeeVehicleAssignmentDto Map(EmployeeVehicleAssignment v) => new()
    {
        Id = v.Id,
        EmployeeId = v.EmployeeId,
        PlateNumber = v.PlateNumber,
        Vin = v.Vin,
        Make = v.Make,
        Model = v.Model,
        Year = v.Year,
        RegistrationExpiryDate = v.RegistrationExpiryDate,
        InsuranceExpiryDate = v.InsuranceExpiryDate,
        AssignedAt = v.AssignedAt,
        OdometerAtAssignment = v.OdometerAtAssignment,
        ReturnedAt = v.ReturnedAt,
        OdometerAtReturn = v.OdometerAtReturn,
        Notes = v.Notes,
    };
}
