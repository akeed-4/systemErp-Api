using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>تقارير الموظفين والحضور والرواتب والإجازات ضمن صلاحية ووحدة الموارد البشرية.</summary>
[Route("api/v1/hr-reports"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class HrReportsController : ErpControllerBase
{
    private readonly IHrReportsService _reports;

    public HrReportsController(IHrReportsService reports) => _reports = reports;

    [HttpGet("employees")]
    public async Task<IActionResult> Employees(CancellationToken ct)
        => Success(await _reports.EmployeesAsync(ct));

    [HttpGet("attendance")]
    public async Task<IActionResult> Attendance([FromQuery] string period, CancellationToken ct)
        => Success(await _reports.AttendanceAsync(period, ct));

    [HttpGet("payroll")]
    public async Task<IActionResult> Payroll([FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct)
        => Success(await _reports.PayrollAsync(from, to, ct));

    [HttpGet("leaves")]
    public async Task<IActionResult> Leaves([FromQuery] DateTime from, [FromQuery] DateTime to, CancellationToken ct)
        => Success(await _reports.LeavesAsync(from, to, ct));
}
