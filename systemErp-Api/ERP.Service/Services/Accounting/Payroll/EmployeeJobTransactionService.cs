using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class EmployeeJobTransactionService : IEmployeeJobTransactionService
{
    private readonly ErpDbContext _db;
    public EmployeeJobTransactionService(ErpDbContext db) => _db = db;

    public async Task<List<EmployeeJobTransactionDto>> ListAsync(Guid employeeId, CancellationToken ct = default)
    {
        await EnsureEmployeeAsync(employeeId, ct);
        var records = await _db.Set<EmployeeJobTransaction>().AsNoTracking()
            .Where(t => t.EmployeeId == employeeId)
            .OrderByDescending(t => t.EffectiveDate).ThenByDescending(t => t.CreatedAt)
            .ToListAsync(ct);
        return records.Select(Map).ToList();
    }

    public async Task<EmployeeJobTransactionDto> CreateAsync(Guid employeeId, EmployeeJobTransactionInputDto dto, CancellationToken ct = default)
    {
        var employee = await _db.Set<Employee>()
            .FirstOrDefaultAsync(e => e.Id == employeeId, ct)
            ?? throw new NotFoundException(Messages.LeaveEmployeeNotFound);
        var type = dto.Type?.Trim() ?? string.Empty;
        var jobTitle = NullIfBlank(dto.JobTitle);
        var reason = dto.Reason?.Trim() ?? string.Empty;
        var notes = NullIfBlank(dto.Notes);
        if (!EmployeeJobTransactionTypes.All.Contains(type)
            || dto.EffectiveDate == default
            || reason.Length == 0 || reason.Length > 500
            || Exceeds(notes, 1000) || Exceeds(jobTitle, 150))
            throw new ValidationFailedException(Messages.EmployeeJobTransactionInvalid);
        if (dto.EffectiveDate.Date > SaudiTime.Today)
            throw new ValidationFailedException(Messages.EmployeeJobTransactionFutureDate);

        var departmentIds = new[] { employee.DepartmentId, dto.DepartmentId }
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var departments = await _db.Set<Department>().AsNoTracking()
            .Where(d => departmentIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, ct);
        if (dto.DepartmentId.HasValue && dto.DepartmentId != employee.DepartmentId
            && (!departments.TryGetValue(dto.DepartmentId.Value, out var department) || !department.IsActive))
            throw new ValidationFailedException(Messages.DepartmentNotFound);

        var branchIds = new[] { employee.BranchId, dto.BranchId }
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var branches = await _db.Set<Branch>().AsNoTracking()
            .Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        if (dto.BranchId.HasValue && dto.BranchId != employee.BranchId
            && (!branches.TryGetValue(dto.BranchId.Value, out var branch) || branch.Status != "active"))
            throw new ValidationFailedException(Messages.BranchNotFound);

        var managerIds = new[] { employee.ManagerEmployeeId, dto.ManagerEmployeeId }
            .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToList();
        var managers = await _db.Set<Employee>().AsNoTracking()
            .Where(e => managerIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id, ct);
        if (dto.ManagerEmployeeId.HasValue && dto.ManagerEmployeeId != employee.ManagerEmployeeId
            && (dto.ManagerEmployeeId == employee.Id
                || !managers.TryGetValue(dto.ManagerEmployeeId.Value, out var manager)
                || manager.Status != EmployeeStatuses.Active))
            throw new ValidationFailedException(Messages.EmployeeManagerInvalid);

        if (employee.DepartmentId == dto.DepartmentId && employee.BranchId == dto.BranchId
            && employee.ManagerEmployeeId == dto.ManagerEmployeeId
            && string.Equals(NullIfBlank(employee.JobTitle), jobTitle, StringComparison.Ordinal))
            throw new ValidationFailedException(Messages.EmployeeJobTransactionNoChange);

        var record = new EmployeeJobTransaction
        {
            EmployeeId = employee.Id,
            Type = type,
            EffectiveDate = dto.EffectiveDate.Date,
            PreviousDepartment = Lookup(departments, employee.DepartmentId),
            Department = Lookup(departments, dto.DepartmentId),
            PreviousBranch = Lookup(branches, employee.BranchId),
            Branch = Lookup(branches, dto.BranchId),
            PreviousManager = ManagerLabel(managers, employee.ManagerEmployeeId),
            Manager = ManagerLabel(managers, dto.ManagerEmployeeId),
            PreviousJobTitle = NullIfBlank(employee.JobTitle),
            JobTitle = jobTitle,
            Reason = reason,
            Notes = notes,
        };
        employee.DepartmentId = dto.DepartmentId;
        employee.BranchId = dto.BranchId;
        employee.ManagerEmployeeId = dto.ManagerEmployeeId;
        employee.JobTitle = jobTitle;
        _db.Add(record);
        await _db.SaveChangesAsync(ct);
        return Map(record);
    }

    private async Task EnsureEmployeeAsync(Guid employeeId, CancellationToken ct)
    {
        if (!await _db.Set<Employee>().AnyAsync(e => e.Id == employeeId, ct))
            throw new NotFoundException(Messages.LeaveEmployeeNotFound);
    }

    private static string? Lookup(IReadOnlyDictionary<Guid, Department> values, Guid? id)
        => id.HasValue && values.TryGetValue(id.Value, out var value) ? value.NameAr : null;

    private static string? Lookup(IReadOnlyDictionary<Guid, Branch> values, Guid? id)
        => id.HasValue && values.TryGetValue(id.Value, out var value) ? value.NameAr : null;

    private static string? ManagerLabel(IReadOnlyDictionary<Guid, Employee> values, Guid? id)
        => id.HasValue && values.TryGetValue(id.Value, out var value) ? $"{value.Code} — {value.NameAr}" : null;

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool Exceeds(string? value, int maxLength) => value is not null && value.Length > maxLength;

    private static EmployeeJobTransactionDto Map(EmployeeJobTransaction t) => new()
    {
        Id = t.Id,
        EmployeeId = t.EmployeeId,
        Type = t.Type,
        EffectiveDate = t.EffectiveDate,
        PreviousDepartment = t.PreviousDepartment,
        Department = t.Department,
        PreviousBranch = t.PreviousBranch,
        Branch = t.Branch,
        PreviousManager = t.PreviousManager,
        Manager = t.Manager,
        PreviousJobTitle = t.PreviousJobTitle,
        JobTitle = t.JobTitle,
        Reason = t.Reason,
        Notes = t.Notes,
        CreatedAt = t.CreatedAt,
    };
}
