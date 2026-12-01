using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class EmployeeCompensationService : IEmployeeCompensationService
{
    private const int MaxReasonLength = 500;
    private const int MaxNotesLength = 1000;
    private readonly ErpDbContext _db;
    private readonly ITransactionRunner _tx;

    public EmployeeCompensationService(ErpDbContext db, ITransactionRunner tx)
    {
        _db = db;
        _tx = tx;
    }

    public async Task<List<EmployeeCompensationDto>> ListAsync(Guid employeeId, CancellationToken ct = default)
    {
        if (!await _db.Set<Employee>().AnyAsync(e => e.Id == employeeId, ct))
            throw new NotFoundException(Messages.LeaveEmployeeNotFound);

        return (await _db.Set<EmployeeCompensationHistory>().AsNoTracking()
                .Where(h => h.EmployeeId == employeeId)
                .OrderByDescending(h => h.EffectiveFrom)
                .ThenByDescending(h => h.CreatedAt)
                .ToListAsync(ct))
            .Select(Map)
            .ToList();
    }

    public Task<EmployeeCompensationDto> CreateAsync(
        Guid employeeId, EmployeeCompensationInputDto dto, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var employee = await _db.Set<Employee>().FirstOrDefaultAsync(e => e.Id == employeeId, token)
                ?? throw new NotFoundException(Messages.LeaveEmployeeNotFound);
            Validate(dto, employee);

            var history = await _db.Set<EmployeeCompensationHistory>()
                .Where(h => h.EmployeeId == employeeId)
                .OrderByDescending(h => h.EffectiveFrom)
                .ToListAsync(token);
            var effectiveFrom = dto.EffectiveFrom.Date;
            if (history.Any(h => h.EffectiveFrom.Date == effectiveFrom))
                throw new ConflictException(Messages.EmployeeCompensationDateInUse);

            if (history.Count == 0 && effectiveFrom > employee.HireDate.Date)
            {
                var baseline = FromEmployee(employee, employee.HireDate.Date, "legacy_baseline");
                _db.Add(baseline);
                history.Add(baseline);
            }

            var entry = new EmployeeCompensationHistory
            {
                EmployeeId = employeeId,
                EffectiveFrom = effectiveFrom,
                BasicSalary = dto.BasicSalary,
                HousingAllowance = dto.HousingAllowance,
                TransportAllowance = dto.TransportAllowance,
                OtherAllowances = dto.OtherAllowances,
                RecurringDeductions = dto.RecurringDeductions,
                EmployeeGosiRate = dto.EmployeeGosiRate,
                EmployerGosiRate = dto.EmployerGosiRate,
                Reason = dto.Reason.Trim(),
                Notes = Blank(dto.Notes),
            };
            _db.Add(entry);

            var current = history.Append(entry)
                .Where(h => h.EffectiveFrom.Date <= SaudiTime.Today)
                .OrderByDescending(h => h.EffectiveFrom)
                .FirstOrDefault();
            if (current == entry) Apply(employee, entry);

            await _db.SaveChangesAsync(token);
            return Map(entry);
        }, ct);

    private static void Validate(EmployeeCompensationInputDto dto, Employee employee)
    {
        if (employee.Status == EmployeeStatuses.Terminated
            || dto.EffectiveFrom == default || dto.EffectiveFrom.Date < employee.HireDate.Date
            || dto.BasicSalary <= 0
            || new[] { dto.HousingAllowance, dto.TransportAllowance, dto.OtherAllowances, dto.RecurringDeductions }.Any(v => v < 0)
            || dto.EmployeeGosiRate is < 0 or > 100 || dto.EmployerGosiRate is < 0 or > 100
            || string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length > MaxReasonLength
            || dto.Notes?.Length > MaxNotesLength)
            throw new ValidationFailedException(Messages.EmployeeCompensationInvalid);
    }

    private static EmployeeCompensationHistory FromEmployee(Employee e, DateTime effectiveFrom, string reason) => new()
    {
        EmployeeId = e.Id,
        EffectiveFrom = effectiveFrom,
        BasicSalary = e.BasicSalary,
        HousingAllowance = e.HousingAllowance,
        TransportAllowance = e.TransportAllowance,
        OtherAllowances = e.OtherAllowances,
        EmployeeGosiRate = e.EmployeeGosiRate,
        EmployerGosiRate = e.EmployerGosiRate,
        Reason = reason,
    };

    private static void Apply(Employee employee, EmployeeCompensationHistory history)
    {
        employee.BasicSalary = history.BasicSalary;
        employee.HousingAllowance = history.HousingAllowance;
        employee.TransportAllowance = history.TransportAllowance;
        employee.OtherAllowances = history.OtherAllowances;
        employee.EmployeeGosiRate = history.EmployeeGosiRate;
        employee.EmployerGosiRate = history.EmployerGosiRate;
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static EmployeeCompensationDto Map(EmployeeCompensationHistory history) => new()
    {
        Id = history.Id,
        EmployeeId = history.EmployeeId,
        EffectiveFrom = history.EffectiveFrom,
        BasicSalary = history.BasicSalary,
        HousingAllowance = history.HousingAllowance,
        TransportAllowance = history.TransportAllowance,
        OtherAllowances = history.OtherAllowances,
        RecurringDeductions = history.RecurringDeductions,
        EmployeeGosiRate = history.EmployeeGosiRate,
        EmployerGosiRate = history.EmployerGosiRate,
        Reason = history.Reason,
        Notes = history.Notes,
        CreatedAt = history.CreatedAt,
    };
}
