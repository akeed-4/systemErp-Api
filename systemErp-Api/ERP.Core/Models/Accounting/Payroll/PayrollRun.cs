namespace ERP.Core.Models.Accounting;

/// <summary>
/// مسير رواتب شهر: سطر لكل موظف وقيد واحد (مصروف الرواتب وحصة المنشأة في التأمينات مقابل الرواتب المستحقة
/// والتأمينات المستحقة). لا يُعدَّل بعد ترحيله؛ يُعكس ثم يُعاد.
/// </summary>
public class PayrollRun : BaseEntity
{
    public string RunNumber { get; set; } = string.Empty;
    /// <summary>الشهر بصيغة yyyy-MM.</summary>
    public string Period { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalEmployeeGosi { get; set; }
    public decimal TotalEmployerGosi { get; set; }
    public decimal TotalLoanDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public Guid? JournalEntryId { get; set; }
    public string Status { get; set; } = "posted"; // draft | posted | reversed
    public string? Notes { get; set; }
    /// <summary>رمز تزامن لمنع تجاوز صافي مستحقات الموظف عند إنشاء دفعات متزامنة.</summary>
    public int DisbursementVersion { get; set; }

    public virtual ICollection<PayrollLine> Lines { get; set; } = new List<PayrollLine>();
    public virtual ICollection<PayrollDisbursement> Disbursements { get; set; } = new List<PayrollDisbursement>();
}

public class PayrollLine : BaseEntity
{
    public Guid PayrollRunId { get; set; }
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
    /// <summary>إضافات الشهر (عمل إضافي، مكافأة).</summary>
    public decimal Additions { get; set; }
    /// <summary>خصومات الشهر التشغيلية، باستثناء التأمينات وأقساط السلف.</summary>
    public decimal Deductions { get; set; }
    /// <summary>الخصم اليدوي المُدخل في المسير (بلا خصم الإجازات والحضور).</summary>
    public decimal ManualDeductions { get; set; }
    public decimal AbsentDays { get; set; }
    public int LateMinutes { get; set; }
    /// <summary>خصم الغياب والتأخير، وهو ضمن Deductions.</summary>
    public decimal AttendanceDeduction { get; set; }
    public decimal OvertimeHours { get; set; }
    /// <summary>أجر العمل الإضافي، وهو ضمن Gross.</summary>
    public decimal OvertimePay { get; set; }
    /// <summary>لقطة سياسة أجر الساعة التي احتُسب بها التأخير والعمل الإضافي في هذا المسير.</summary>
    public int WorkHoursPerDay { get; set; } = 8;
    public decimal OvertimeBasicPremiumPercent { get; set; } = 50;
    public decimal UnpaidLeaveDays { get; set; }
    public decimal LeaveDeduction { get; set; }
    /// <summary>أقساط السلف المخصومة من الصافي (سداد لا مصروف).</summary>
    public decimal LoanDeduction { get; set; }
    public decimal Gross { get; set; }
    public decimal EmployeeGosi { get; set; }
    public decimal EmployerGosi { get; set; }
    public decimal Net { get; set; }
    public Guid? CostCenterId { get; set; }
}
