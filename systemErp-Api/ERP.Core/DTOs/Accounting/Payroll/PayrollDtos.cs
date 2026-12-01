namespace ERP.Core.DTOs.Accounting;

public class CreateEmployeeDto
{
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public string? Nationality { get; set; }
    public string? Gender { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactRelationship { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? MaritalStatus { get; set; }
    public string? WorkLocation { get; set; }
    public string? NationalId { get; set; }
    public string IdType { get; set; } = "national_id";
    public DateTime? IdExpiryDate { get; set; }
    public string? PassportNumber { get; set; }
    public DateTime? PassportExpiryDate { get; set; }
    public string? DrivingLicenseNumber { get; set; }
    public DateTime? DrivingLicenseExpiryDate { get; set; }
    public string? MedicalInsuranceProvider { get; set; }
    public string? MedicalInsuranceNumber { get; set; }
    public DateTime? MedicalInsuranceExpiryDate { get; set; }
    public string? WorkPermitNumber { get; set; }
    public DateTime? WorkPermitExpiryDate { get; set; }
    public string? VisaType { get; set; }
    public string? VisaNumber { get; set; }
    public DateTime? VisaExpiryDate { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ManagerEmployeeId { get; set; }
    public string? JobTitle { get; set; }
    public DateTime HireDate { get; set; }
    public string ContractType { get; set; } = "unlimited";
    public DateTime? ContractStartDate { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public DateTime? ProbationEndDate { get; set; }
    public int? AnnualLeaveDays { get; set; }
    public decimal OpeningLeaveBalance { get; set; }
    public DateTime? OpeningLeaveBalanceDate { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal EmployeeGosiRate { get; set; }
    public decimal EmployerGosiRate { get; set; }
    public string? GosiNumber { get; set; }
    public string? BankName { get; set; }
    public string? Iban { get; set; }
    public Guid? CostCenterId { get; set; }
    public string Status { get; set; } = "active";
    public DateTime? TerminationDate { get; set; }
    public string? TerminationReason { get; set; }
    public string? Notes { get; set; }
}

public class UpdateEmployeeDto : CreateEmployeeDto
{
}

public class EmployeeDto : CreateEmployeeDto
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>حساب بوابة الموظف إن دُعي؛ يُضبط من الدعوة فقط لا من نموذج الموظف.</summary>
    public Guid? UserId { get; set; }
}

public class EmployeeDocumentDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; }
    public DateTime? IssueDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Issuer { get; set; }
    public string? Notes { get; set; }
}

public class EmployeeJobTransactionInputDto
{
    public string Type { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public Guid? DepartmentId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ManagerEmployeeId { get; set; }
    public string? JobTitle { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class EmployeeJobTransactionDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime EffectiveDate { get; set; }
    public string? PreviousDepartment { get; set; }
    public string? Department { get; set; }
    public string? PreviousBranch { get; set; }
    public string? Branch { get; set; }
    public string? PreviousManager { get; set; }
    public string? Manager { get; set; }
    public string? PreviousJobTitle { get; set; }
    public string? JobTitle { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EmployeeCustodyIssueDto
{
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? ConditionAtIssue { get; set; }
    public string? Notes { get; set; }
}

public class EmployeeCustodyReturnDto
{
    public DateTime ReturnedAt { get; set; }
    public string? ConditionAtReturn { get; set; }
}

public class EmployeeCustodyDto : EmployeeCustodyIssueDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? ConditionAtReturn { get; set; }
    public string? Status { get; set; }
}

public class EmployeeVehicleAssignmentInputDto
{
    public string PlateNumber { get; set; } = string.Empty;
    public string? Vin { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int? Year { get; set; }
    public DateTime? RegistrationExpiryDate { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime AssignedAt { get; set; }
    public decimal OdometerAtAssignment { get; set; }
    public string? Notes { get; set; }
}

public class EmployeeVehicleReturnDto
{
    public DateTime ReturnedAt { get; set; }
    public decimal OdometerAtReturn { get; set; }
}

public class EmployeeVehicleAssignmentDto : EmployeeVehicleAssignmentInputDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public decimal? OdometerAtReturn { get; set; }
}

public class EmployeeCompensationInputDto
{
    public DateTime EffectiveFrom { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal RecurringDeductions { get; set; }
    /// <summary>نسب التأمينات المحفوظة في لقطة المسير.</summary>
    public decimal EmployeeGosiRate { get; set; }
    public decimal EmployerGosiRate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class EmployeeCompensationDto : EmployeeCompensationInputDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>إضافات وخصومات موظف في شهر المسير.</summary>
public class PayrollAdjustmentDto
{
    public Guid EmployeeId { get; set; }
    public decimal Additions { get; set; }
    public decimal Deductions { get; set; }
}

public class PayrollRunRequestDto
{
    /// <summary>الشهر بصيغة yyyy-MM.</summary>
    public string Period { get; set; } = string.Empty;
    public List<PayrollAdjustmentDto> Adjustments { get; set; } = new();
    public string? Notes { get; set; }
}

public class PayrollLineDto
{
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal RecurringDeductions { get; set; }
    public decimal EmployeeGosiRate { get; set; }
    public decimal EmployerGosiRate { get; set; }
    public decimal Additions { get; set; }
    /// <summary>كل خصومات الشهر: اليدوية والمتكررة وخصم الإجازة غير المدفوعة والحضور.</summary>
    public decimal Deductions { get; set; }
    /// <summary>الخصم اليدوي المُدخل في المسير.</summary>
    public decimal ManualDeductions { get; set; }
    public decimal AbsentDays { get; set; }
    public int LateMinutes { get; set; }
    /// <summary>خصم الغياب والتأخير، وهو ضمن Deductions.</summary>
    public decimal AttendanceDeduction { get; set; }
    public decimal OvertimeHours { get; set; }
    /// <summary>أجر العمل الإضافي، وهو ضمن Gross.</summary>
    public decimal OvertimePay { get; set; }
    public int WorkHoursPerDay { get; set; }
    public decimal OvertimeBasicPremiumPercent { get; set; }
    /// <summary>أيام الإجازة بلا أجر في الشهر (يوم بنصف أجر = نصف يوم).</summary>
    public decimal UnpaidLeaveDays { get; set; }
    /// <summary>خصم الإجازة غير المدفوعة، وهو ضمن Deductions.</summary>
    public decimal LeaveDeduction { get; set; }
    /// <summary>أقساط السلف المخصومة من الصافي.</summary>
    public decimal LoanDeduction { get; set; }
    public decimal Gross { get; set; }
    public decimal EmployeeGosi { get; set; }
    public decimal EmployerGosi { get; set; }
    public decimal Net { get; set; }
}

public class PayrollRunDto
{
    /// <summary>فارغ في المعاينة قبل الترحيل.</summary>
    public Guid? Id { get; set; }
    public string? RunNumber { get; set; }
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalEmployeeGosi { get; set; }
    public decimal TotalEmployerGosi { get; set; }
    public decimal TotalLoanDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string Status { get; set; } = "preview";
    public string? Notes { get; set; }
    public List<PayrollLineDto> Lines { get; set; } = new();
}

public class PayrollDisbursementInputDto
{
    public Guid EmployeeId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethodCode { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public string? Notes { get; set; }
}

public class HrPayrollSettingsInputDto
{
    public DateTime EffectiveFrom { get; set; }
    public int WorkHoursPerDay { get; set; }
    public decimal OvertimeBasicPremiumPercent { get; set; }
    public string? Notes { get; set; }
}

public class HrPayrollSettingsDto : HrPayrollSettingsInputDto
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PayrollDisbursementDto : PayrollDisbursementInputDto
{
    public Guid Id { get; set; }
    public string DisbursementNumber { get; set; } = string.Empty;
    public Guid PayrollRunId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string PaymentAccountCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Guid? JournalEntryId { get; set; }
}

/// <summary>كشف راتب الموظف في مسير معتمد (مرحّل أو معكوس): سطره في المسير مع رقم المسير وشهره وحالته.</summary>
public class MyPayslipDto : PayrollLineDto
{
    public Guid RunId { get; set; }
    public string RunNumber { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    /// <summary>posted | reversed (المسودة لا تظهر للموظف قبل اعتمادها).</summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>رواتب الموظف في البوابة: راتبه الحالي من ملفه، وكشوف رواتبه في المسيرات المعتمدة.</summary>
public class MyPayrollDto
{
    public string EmployeeCode { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? DepartmentName { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal TotalSalary { get; set; }
    public decimal EmployeeGosiRate { get; set; }
    public string? BankName { get; set; }
    /// <summary>الآيبان مخفياً عدا آخر أربعة أرقام.</summary>
    public string? MaskedIban { get; set; }
    public List<MyPayslipDto> Payslips { get; set; } = new();
}
