using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Accounting;

public interface IEmployeeService : ICrudService<EmployeeDto, CreateEmployeeDto, UpdateEmployeeDto>
{
    /// <summary>وثائق وعقود الموظفين على رأس العمل التي انتهت أو تنتهي خلال عدد الأيام المحدد، الأقرب أولاً.</summary>
    Task<List<EmployeeAlertDto>> GetExpiringAsync(int days, CancellationToken ct = default);
    Task<EmployeeSummaryDto> GetSummaryAsync(CancellationToken ct = default);
}

public interface IEmployeeDocumentService
{
    Task<List<EmployeeDocumentDto>> ListAsync(Guid employeeId, CancellationToken ct = default);
    Task<EmployeeDocumentDto> CreateAsync(Guid employeeId, EmployeeDocumentDto dto, CancellationToken ct = default);
    Task<EmployeeDocumentDto> UpdateAsync(Guid employeeId, Guid id, EmployeeDocumentDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid employeeId, Guid id, CancellationToken ct = default);
}

public interface IEmployeeJobTransactionService
{
    Task<List<EmployeeJobTransactionDto>> ListAsync(Guid employeeId, CancellationToken ct = default);
    Task<EmployeeJobTransactionDto> CreateAsync(Guid employeeId, EmployeeJobTransactionInputDto dto, CancellationToken ct = default);
}

public interface IEmployeeCustodyService
{
    Task<List<EmployeeCustodyDto>> ListAsync(Guid employeeId, CancellationToken ct = default);
    Task<EmployeeCustodyDto> IssueAsync(Guid employeeId, EmployeeCustodyIssueDto dto, CancellationToken ct = default);
    Task<EmployeeCustodyDto> ReturnAsync(Guid employeeId, Guid custodyId, EmployeeCustodyReturnDto dto, CancellationToken ct = default);
}

public interface IEmployeeVehicleService
{
    Task<List<EmployeeVehicleAssignmentDto>> ListAsync(Guid employeeId, CancellationToken ct = default);
    Task<EmployeeVehicleAssignmentDto> AssignAsync(Guid employeeId, EmployeeVehicleAssignmentInputDto dto, CancellationToken ct = default);
    Task<EmployeeVehicleAssignmentDto> ReturnAsync(Guid employeeId, Guid assignmentId, EmployeeVehicleReturnDto dto, CancellationToken ct = default);
}

public interface IEmployeeCompensationService
{
    Task<List<EmployeeCompensationDto>> ListAsync(Guid employeeId, CancellationToken ct = default);
    Task<EmployeeCompensationDto> CreateAsync(Guid employeeId, EmployeeCompensationInputDto dto, CancellationToken ct = default);
}

public interface IDepartmentService : ICrudService<DepartmentDto, CreateDepartmentDto, UpdateDepartmentDto> { }

/// <summary>الحضور اليومي: كشف يوم، استيراد جماعي، وملخص شهري بأثره على المسير.</summary>
public interface IAttendanceService
{
    Task<List<AttendanceDayRowDto>> GetDayAsync(DateTime date, CancellationToken ct = default);
    Task<List<AttendanceDayRowDto>> SaveDayAsync(SaveAttendanceDayDto request, CancellationToken ct = default);
    Task<ImportResultDto> ImportAsync(List<AttendanceImportRowDto> rows, CancellationToken ct = default);
    Task<List<AttendanceSummaryRowDto>> GetSummaryAsync(string period, CancellationToken ct = default);
    /// <summary>
    /// يسجّل حضوراً ميدانياً تحقّق منه <see cref="IFieldAttendanceService"/> في سجل اليوم بقواعده: الشهر المرحّل مقفل،
    /// وسجل واحد للموظف في اليوم (يومٌ سجّلته الموارد البشرية لا يُسجَّل ميدانياً)، وحضور واحد وانصراف واحد.
    /// </summary>
    Task RecordFieldCheckInAsync(FieldPunchCommand punch, CancellationToken ct = default);
    Task RecordFieldCheckOutAsync(FieldPunchCommand punch, CancellationToken ct = default);
    /// <summary>
    /// قرار مراجع المشروع في استثناء خارج النطاق (الشهر المرحّل مقفل، ولا يراجع الموظف استثناءه). رفض الحضور يجعل اليوم غياباً،
    /// ورفض الانصراف يُسقط ساعات العمل؛ وتعدّل الموارد البشرية بعده ما تراه من كشف اليوم. يعيد تاريخ السجل.
    /// </summary>
    Task<DateTime> ReviewFieldExceptionAsync(Guid contractId, Guid punchId, bool approve, string? note, CancellationToken ct = default);
}

/// <summary>مسير الرواتب الشهري: معاينة، مسودة تُراجَع ثم تُعتمد وتُرحَّل بقيد واحد، سجل، عكس، وملف حماية الأجور.</summary>
public interface IPayrollService
{
    Task<PayrollRunDto> PreviewAsync(PayrollRunRequestDto request, CancellationToken ct = default);
    /// <summary>يحفظ مسير الشهر مسودة (أو يعيد حساب مسودته الموجودة) دون أثر محاسبي.</summary>
    Task<PayrollRunDto> SaveDraftAsync(PayrollRunRequestDto request, CancellationToken ct = default);
    /// <summary>يعتمد المسودة ويرحّلها. إن تغيّرت بيانات الشهر منذ حفظها يُرفض حتى تُعاد حسابها.</summary>
    Task<PayrollRunDto> ApproveAsync(Guid id, CancellationToken ct = default);
    Task DeleteDraftAsync(Guid id, CancellationToken ct = default);
    /// <summary>ترحيل مباشر بلا مسودة.</summary>
    Task<PayrollRunDto> PostAsync(PayrollRunRequestDto request, CancellationToken ct = default);
    Task<List<PayrollRunDto>> ListAsync(CancellationToken ct = default);
    Task<PayrollRunDto> GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>يعكس قيد المسير ويفتح الشهر لمسير جديد.</summary>
    Task<PayrollRunDto> ReverseAsync(Guid id, CancellationToken ct = default);
    /// <summary>ملف رواتب مسير مرحّل لرفعه للبنك (حماية الأجور) بصيغة CSV عامة.</summary>
    Task<TextFileDto> GetWageFileAsync(Guid id, CancellationToken ct = default);
}

/// <summary>صرف مستحقات موظفي مسير مرحّل على دفعات قابلة للمراجعة والترحيل والعكس.</summary>
public interface IPayrollDisbursementService
{
    Task<List<PayrollDisbursementDto>> ListAsync(Guid runId, CancellationToken ct = default);
    Task<PayrollDisbursementDto> GetAsync(Guid id, CancellationToken ct = default);
    Task<PayrollDisbursementDto> GetAsync(Guid runId, Guid id, CancellationToken ct = default);
    Task<PayrollDisbursementDto> CreateDraftAsync(Guid runId, PayrollDisbursementInputDto request, CancellationToken ct = default);
    Task<PayrollDisbursementDto> ApproveAsync(Guid runId, Guid disbursementId, CancellationToken ct = default);
    Task<PayrollDisbursementDto> ApproveByIdAsync(Guid disbursementId, CancellationToken ct = default);
    Task DeleteDraftAsync(Guid runId, Guid disbursementId, CancellationToken ct = default);
    Task<PayrollDisbursementDto> ReverseAsync(Guid runId, Guid disbursementId, CancellationToken ct = default);
}

/// <summary>تقارير الموارد البشرية المقيدة ببيانات المنشأة الحالية.</summary>
public interface IHrReportsService
{
    Task<List<HrEmployeeReportDto>> EmployeesAsync(CancellationToken ct = default);
    Task<List<AttendanceSummaryRowDto>> AttendanceAsync(string period, CancellationToken ct = default);
    Task<List<HrPayrollReportDto>> PayrollAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<List<HrLeaveReportDto>> LeavesAsync(DateTime from, DateTime to, CancellationToken ct = default);
}

/// <summary>إعدادات موارد بشرية مؤرخة؛ تُضاف نسخ جديدة ولا تُعدّل السجلات السابقة.</summary>
public interface IHrPayrollSettingsService
{
    Task<List<HrPayrollSettingsDto>> ListAsync(CancellationToken ct = default);
    Task<HrPayrollSettingsDto> CreateAsync(HrPayrollSettingsInputDto request, CancellationToken ct = default);
}
