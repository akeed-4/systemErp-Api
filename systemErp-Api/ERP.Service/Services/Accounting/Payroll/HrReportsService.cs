using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

public class HrReportsService : IHrReportsService
{
    private readonly ErpDbContext _db;
    private readonly IAttendanceService _attendance;

    public HrReportsService(ErpDbContext db, IAttendanceService attendance)
    {
        _db = db;
        _attendance = attendance;
    }

    public async Task<List<HrEmployeeReportDto>> EmployeesAsync(CancellationToken ct = default)
    {
        var employees = await _db.Set<Employee>().AsNoTracking()
            .OrderBy(e => e.Code)
            .ToListAsync(ct);
        var departmentIds = employees.Where(e => e.DepartmentId.HasValue).Select(e => e.DepartmentId!.Value).Distinct().ToList();
        var branchIds = employees.Where(e => e.BranchId.HasValue).Select(e => e.BranchId!.Value).Distinct().ToList();
        var departments = await _db.Set<Department>().AsNoTracking().Where(d => departmentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.NameAr, ct);
        var branches = await _db.Set<Branch>().AsNoTracking().Where(b => branchIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.NameAr, ct);

        return employees.Select(e => new HrEmployeeReportDto
        {
            EmployeeId = e.Id,
            EmployeeCode = e.Code,
            EmployeeName = e.NameAr,
            DepartmentName = e.DepartmentId.HasValue ? departments.GetValueOrDefault(e.DepartmentId.Value) : null,
            BranchName = e.BranchId.HasValue ? branches.GetValueOrDefault(e.BranchId.Value) : null,
            JobTitle = e.JobTitle,
            HireDate = e.HireDate,
            ContractEndDate = e.ContractEndDate,
            Status = e.Status,
        }).ToList();
    }

    public Task<List<AttendanceSummaryRowDto>> AttendanceAsync(string period, CancellationToken ct = default)
        => _attendance.GetSummaryAsync(period, ct);

    public async Task<List<HrPayrollReportDto>> PayrollAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        ValidateRange(from, to);
        var start = from.Date;
        var end = to.Date.AddDays(1);
        var runs = await _db.Set<PayrollRun>().AsNoTracking()
            .Where(r => r.Date >= start && r.Date < end)
            .OrderByDescending(r => r.Period)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
        var runIds = runs.Select(r => r.Id).ToList();
        var paidByRun = await _db.Set<PayrollDisbursement>().AsNoTracking()
            .Where(d => runIds.Contains(d.PayrollRunId) && d.Status == PayrollDisbursementStatuses.Posted)
            .GroupBy(d => d.PayrollRunId)
            .Select(g => new { RunId = g.Key, Amount = g.Sum(d => d.Amount) })
            .ToDictionaryAsync(g => g.RunId, g => g.Amount, ct);
        var employeeCounts = await _db.Set<PayrollLine>().AsNoTracking()
            .Where(l => runIds.Contains(l.PayrollRunId))
            .GroupBy(l => l.PayrollRunId)
            .Select(g => new { RunId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.RunId, g => g.Count, ct);

        return runs.Select(r =>
        {
            var paid = paidByRun.GetValueOrDefault(r.Id);
            return new HrPayrollReportDto
            {
                PayrollRunId = r.Id,
                RunNumber = r.RunNumber,
                Period = r.Period,
                Date = r.Date,
                Status = r.Status,
                EmployeeCount = employeeCounts.GetValueOrDefault(r.Id),
                TotalGross = r.TotalGross,
                TotalDeductions = r.TotalDeductions,
                TotalNet = r.TotalNet,
                TotalPaid = paid,
                Outstanding = r.Status == "posted" ? Math.Max(0, r.TotalNet - paid) : 0,
            };
        }).ToList();
    }

    public async Task<List<HrLeaveReportDto>> LeavesAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        ValidateRange(from, to);
        var start = from.Date;
        var end = to.Date;
        return await _db.Set<LeaveRequest>().AsNoTracking()
            .Where(r => r.StartDate <= end && r.EndDate >= start)
            .OrderByDescending(r => r.StartDate)
            .ThenBy(r => r.EmployeeCode)
            .Select(r => new HrLeaveReportDto
            {
                LeaveRequestId = r.Id,
                RequestNumber = r.RequestNumber,
                EmployeeCode = r.EmployeeCode,
                EmployeeName = r.EmployeeName,
                LeaveTypeName = r.LeaveTypeName,
                StartDate = r.StartDate,
                EndDate = r.EndDate,
                Days = r.Days,
                PayPercent = r.PayPercent,
                Status = r.Status,
                Reason = r.Reason,
            })
            .ToListAsync(ct);
    }

    private static void ValidateRange(DateTime from, DateTime to)
    {
        if (from == default || to == default || from.Date > to.Date)
            throw new ValidationFailedException(Messages.HrReportDateRangeInvalid);
    }
}
