using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>ملفات الموظفين، مع تنبيهات انتهاء الوثائق والعقود ومؤشرات الموارد البشرية.</summary>
[Route("api/v1/employees"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class EmployeesController : CrudController<EmployeeDto, CreateEmployeeDto, UpdateEmployeeDto>
{
    private const int DefaultAlertDays = 60;
    private readonly IEmployeeService _employees;
    private readonly IEmployeeDocumentService _documents;
    private readonly IEmployeeJobTransactionService _jobTransactions;
    private readonly IEmployeeCustodyService _custody;
    private readonly IEmployeeVehicleService _vehicles;
    private readonly IEmployeeCompensationService _compensation;
    private readonly IEmployeePortalService _portal;
    public EmployeesController(IEmployeeService s, IEmployeePortalService portal, IEmployeeDocumentService documents,
        IEmployeeJobTransactionService jobTransactions, IEmployeeCustodyService custody, IEmployeeVehicleService vehicles,
        IEmployeeCompensationService compensation) : base(s)
    {
        _employees = s; _portal = portal; _documents = documents; _jobTransactions = jobTransactions;
        _custody = custody; _vehicles = vehicles; _compensation = compensation;
    }

    /// <summary>
    /// الموظف الجديد ببريد يُدعى لبوابته فوراً: يصله بريد لتعيين كلمة المرور ثم الدخول لشاشاته. تعذّر الدعوة (بريد مسجّل
    /// لدى منشأة أخرى مثلاً) لا يُلغي حفظ الموظف، وتبقى الدعوة متاحة يدوياً من ملفه.
    /// </summary>
    public override async Task<IActionResult> Create([FromBody] CreateEmployeeDto dto, CancellationToken ct)
    {
        var created = await _employees.CreateAsync(dto, ct);
        var invited = await TryInviteAsync(created, ct);
        if (invited) created = await _employees.GetAsync(created.Id, ct); // بربط حساب البوابة
        return Created($"{Request.Path}/{created.Id}",
            ApiResponse<EmployeeDto>.Ok(created, invited ? Messages.EmployeeCreatedPortalInviteSent : Messages.CreatedSuccessfully).WithStatus(201));
    }

    /// <summary>موظف أُضيف بريده لاحقاً ولم يُدعَ بعد: يُدعى عند الحفظ.</summary>
    public override async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmployeeDto dto, CancellationToken ct)
    {
        var updated = await _employees.UpdateAsync(id, dto, ct);
        var invited = updated.UserId == null && await TryInviteAsync(updated, ct);
        if (invited) updated = await _employees.GetAsync(id, ct);
        return Success(updated, invited ? Messages.EmployeeUpdatedPortalInviteSent : Messages.UpdatedSuccessfully);
    }

    private async Task<bool> TryInviteAsync(EmployeeDto employee, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(employee.Email) || employee.Status != EmployeeStatuses.Active) return false;
        try { return (await _portal.InviteAsync(employee.Id, ct)).EmailSent; }
        catch (ErpException) { return false; }
    }

    // ---------- بوابة الموظف: حالة الدخول، الدعوة، الإيقاف ----------
    [HttpGet("{id:guid}/portal-access")]
    public async Task<IActionResult> PortalAccess(Guid id, CancellationToken ct) => Success(await _portal.GetAccessAsync(id, ct));

    /// <summary>ينشئ حساب البوابة ويعيد رمز الدعوة (مرة واحدة) لتبني الواجهة منه الرابط.</summary>
    [HttpPost("{id:guid}/portal-access/invite"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> InviteToPortal(Guid id, CancellationToken ct) => Success(await _portal.InviteAsync(id, ct), Messages.PortalInviteCreated);

    [HttpPost("{id:guid}/portal-access/revoke"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> RevokePortalAccess(Guid id, CancellationToken ct) => Success(await _portal.RevokeAsync(id, ct), Messages.PortalAccessRevoked);

    /// <summary>هويات وجوازات وعقود انتهت أو تنتهي خلال days يوماً، وفترات تجربة تنتهي خلالها.</summary>
    [HttpGet("expiring")]
    public async Task<IActionResult> Expiring([FromQuery] int? days, CancellationToken ct)
        => Success(await _employees.GetExpiringAsync(days ?? DefaultAlertDays, ct));

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Success(await _employees.GetSummaryAsync(ct));

    [HttpGet("{id:guid}/documents"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> Documents(Guid id, CancellationToken ct) => Success(await _documents.ListAsync(id, ct));

    [HttpPost("{id:guid}/documents"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> CreateDocument(Guid id, [FromBody] EmployeeDocumentDto dto, CancellationToken ct)
        => Success(await _documents.CreateAsync(id, dto, ct), Messages.CreatedSuccessfully);

    [HttpPut("{id:guid}/documents/{documentId:guid}"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> UpdateDocument(Guid id, Guid documentId, [FromBody] EmployeeDocumentDto dto, CancellationToken ct)
        => Success(await _documents.UpdateAsync(id, documentId, dto, ct), Messages.UpdatedSuccessfully);

    [HttpDelete("{id:guid}/documents/{documentId:guid}"), RequireScreen("hr", ScreenAction.Delete)]
    public async Task<IActionResult> DeleteDocument(Guid id, Guid documentId, CancellationToken ct)
    {
        await _documents.DeleteAsync(id, documentId, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    [HttpGet("{id:guid}/job-transactions"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> JobTransactions(Guid id, CancellationToken ct)
        => Success(await _jobTransactions.ListAsync(id, ct));

    [HttpPost("{id:guid}/job-transactions"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> CreateJobTransaction(Guid id, [FromBody] EmployeeJobTransactionInputDto dto, CancellationToken ct)
        => Success(await _jobTransactions.CreateAsync(id, dto, ct), Messages.CreatedSuccessfully);

    [HttpGet("{id:guid}/custody"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> Custody(Guid id, CancellationToken ct)
        => Success(await _custody.ListAsync(id, ct));

    [HttpPost("{id:guid}/custody"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> IssueCustody(Guid id, [FromBody] EmployeeCustodyIssueDto dto, CancellationToken ct)
        => Success(await _custody.IssueAsync(id, dto, ct), Messages.CreatedSuccessfully);

    [HttpPost("{id:guid}/custody/{custodyId:guid}/return"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> ReturnCustody(Guid id, Guid custodyId, [FromBody] EmployeeCustodyReturnDto dto, CancellationToken ct)
        => Success(await _custody.ReturnAsync(id, custodyId, dto, ct), Messages.UpdatedSuccessfully);

    [HttpGet("{id:guid}/vehicles"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> EmployeeVehicles(Guid id, CancellationToken ct)
        => Success(await _vehicles.ListAsync(id, ct));

    [HttpPost("{id:guid}/vehicles"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> AssignVehicle(Guid id, [FromBody] EmployeeVehicleAssignmentInputDto dto, CancellationToken ct)
        => Success(await _vehicles.AssignAsync(id, dto, ct), Messages.CreatedSuccessfully);

    [HttpPost("{id:guid}/vehicles/{assignmentId:guid}/return"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> ReturnVehicle(Guid id, Guid assignmentId, [FromBody] EmployeeVehicleReturnDto dto, CancellationToken ct)
        => Success(await _vehicles.ReturnAsync(id, assignmentId, dto, ct), Messages.UpdatedSuccessfully);

    [HttpGet("{id:guid}/compensation"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> CompensationHistory(Guid id, CancellationToken ct)
        => Success(await _compensation.ListAsync(id, ct));

    [HttpPost("{id:guid}/compensation"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> CreateCompensation(Guid id, [FromBody] EmployeeCompensationInputDto dto, CancellationToken ct)
        => Success(await _compensation.CreateAsync(id, dto, ct), Messages.CreatedSuccessfully);
}

[Route("api/v1/departments"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class DepartmentsController : CrudController<DepartmentDto, CreateDepartmentDto, UpdateDepartmentDto>
{
    public DepartmentsController(IDepartmentService s) : base(s) { }
}

/// <summary>الحضور اليومي: كشف يوم لكل الموظفين، استيراد جماعي، وملخص شهري.</summary>
[Route("api/v1/attendance"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class AttendanceController : ErpControllerBase
{
    private readonly IAttendanceService _attendance;
    public AttendanceController(IAttendanceService attendance) => _attendance = attendance;

    [HttpGet("day")]
    public async Task<IActionResult> Day([FromQuery] DateTime date, CancellationToken ct) => Success(await _attendance.GetDayAsync(date, ct));

    [HttpPut("day"), RequireScreen("hr", ScreenAction.Edit)]
    public async Task<IActionResult> SaveDay([FromBody] SaveAttendanceDayDto request, CancellationToken ct)
        => Success(await _attendance.SaveDayAsync(request, ct), Messages.UpdatedSuccessfully);

    [HttpPost("import"), RequireScreen("hr", ScreenAction.Import, Legacy = ScreenAction.Create)]
    public async Task<IActionResult> Import([FromBody] List<AttendanceImportRowDto> rows, CancellationToken ct) => Success(await _attendance.ImportAsync(rows, ct));

    /// <summary>ملخص الشهر (period = yyyy-MM) لكل موظف له سجلات، مع أثره المتوقع على المسير.</summary>
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] string period, CancellationToken ct) => Success(await _attendance.GetSummaryAsync(period, ct));
}

/// <summary>مسير الرواتب الشهري: معاينة، مسودة واعتماد، ترحيل، سجل، عكس، وملف حماية الأجور.</summary>
[Route("api/v1/payroll"), RequireScreen("hr"), RequireModule(PlatformModules.Hr)]
public class PayrollController : ErpControllerBase
{
    private readonly IPayrollService _payroll;
    private readonly IPayrollDisbursementService _disbursements;
    public PayrollController(IPayrollService payroll, IPayrollDisbursementService disbursements)
    {
        _payroll = payroll;
        _disbursements = disbursements;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Success(await _payroll.ListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Success(await _payroll.GetAsync(id, ct));

    [HttpPost("preview")]
    public async Task<IActionResult> Preview([FromBody] PayrollRunRequestDto request, CancellationToken ct) => Success(await _payroll.PreviewAsync(request, ct));

    /// <summary>يحفظ مسير الشهر مسودة للمراجعة (أو يعيد حساب مسودته).</summary>
    [HttpPost("draft"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> SaveDraft([FromBody] PayrollRunRequestDto request, CancellationToken ct)
        => Success(await _payroll.SaveDraftAsync(request, ct), Messages.PayrollDraftSaved);

    [HttpPost("{id:guid}/approve"), RequireScreen("hr", ScreenAction.Approve)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        // سياسة اعتماد منطبقة: يبقى المسير مسودة ويُرحَّل عند اعتمادها
        if (await HoldForApprovalAsync("payroll", ApprovalDocumentCatalog.Approve, id, null, ct) is { } held) return held;
        return Success(await _payroll.ApproveAsync(id, ct), Messages.PayrollPosted);
    }

    [HttpDelete("{id:guid}"), RequireScreen("hr", ScreenAction.Delete)]
    public async Task<IActionResult> DeleteDraft(Guid id, CancellationToken ct)
    {
        await _payroll.DeleteDraftAsync(id, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    /// <summary>ملف رواتب مسير مرحّل لرفعه للبنك (حماية الأجور).</summary>
    [HttpGet("{id:guid}/wagefile"), RequireScreen("hr", ScreenAction.Export)]
    public async Task<IActionResult> WageFile(Guid id, CancellationToken ct) => Success(await _payroll.GetWageFileAsync(id, ct));

    [HttpPost("post"), RequireScreen("hr", ScreenAction.Post, Legacy = ScreenAction.Create)]
    public async Task<IActionResult> Post([FromBody] PayrollRunRequestDto request, CancellationToken ct)
    {
        if (await HoldForApprovalAsync("payroll", ApprovalDocumentCatalog.Post, null, request, ct) is { } held) return held;
        return Success(await _payroll.PostAsync(request, ct), Messages.PayrollPosted);
    }

    [HttpPost("{id:guid}/reverse"), RequireScreen("hr", ScreenAction.Cancel, Legacy = ScreenAction.Create)]
    public async Task<IActionResult> Reverse(Guid id, CancellationToken ct) => Success(await _payroll.ReverseAsync(id, ct), Messages.PayrollReversed);

    [HttpGet("{id:guid}/disbursements"), RequireScreen("hr", ScreenAction.View)]
    public async Task<IActionResult> Disbursements(Guid id, CancellationToken ct)
        => Success(await _disbursements.ListAsync(id, ct));

    [HttpPost("{id:guid}/disbursements"), RequireScreen("hr", ScreenAction.Create)]
    public async Task<IActionResult> CreateDisbursement(Guid id, [FromBody] PayrollDisbursementInputDto request, CancellationToken ct)
        => Success(await _disbursements.CreateDraftAsync(id, request, ct), Messages.PayrollDisbursementDraftSaved);

    [HttpPost("{id:guid}/disbursements/{disbursementId:guid}/approve"), RequireScreen("hr", ScreenAction.Approve)]
    public async Task<IActionResult> ApproveDisbursement(Guid id, Guid disbursementId, CancellationToken ct)
    {
        await _disbursements.GetAsync(id, disbursementId, ct);
        if (await HoldForApprovalAsync("payroll-disbursement", ApprovalDocumentCatalog.Approve, disbursementId, null, ct) is { } held)
            return held;
        return Success(await _disbursements.ApproveAsync(id, disbursementId, ct), Messages.PayrollDisbursementPosted);
    }

    [HttpDelete("{id:guid}/disbursements/{disbursementId:guid}"), RequireScreen("hr", ScreenAction.Delete)]
    public async Task<IActionResult> DeleteDisbursementDraft(Guid id, Guid disbursementId, CancellationToken ct)
    {
        await _disbursements.DeleteDraftAsync(id, disbursementId, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    [HttpPost("{id:guid}/disbursements/{disbursementId:guid}/reverse"), RequireScreen("hr", ScreenAction.Cancel)]
    public async Task<IActionResult> ReverseDisbursement(Guid id, Guid disbursementId, CancellationToken ct)
        => Success(await _disbursements.ReverseAsync(id, disbursementId, ct), Messages.PayrollDisbursementReversed);
}
