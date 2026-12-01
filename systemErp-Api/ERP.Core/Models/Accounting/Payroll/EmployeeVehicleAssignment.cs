namespace ERP.Core.Models.Accounting;

/// <summary>مركبة منشأة مسلّمة للموظف؛ تحفظ بيانات المركبة وقراءات العداد لكل فترة عهدة.</summary>
public class EmployeeVehicleAssignment : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string? Vin { get; set; }
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int? Year { get; set; }
    public DateTime? RegistrationExpiryDate { get; set; }
    public DateTime? InsuranceExpiryDate { get; set; }
    public DateTime AssignedAt { get; set; }
    public decimal OdometerAtAssignment { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public decimal? OdometerAtReturn { get; set; }
    public string? Notes { get; set; }
}
