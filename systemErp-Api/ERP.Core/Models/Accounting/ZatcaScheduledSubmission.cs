namespace ERP.Core.Models.Accounting;

public class ZatcaScheduledSubmission : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
    public DateTime? LeaseUntilUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public string Status { get; set; } = "scheduled";
    public string? LastMessage { get; set; }
}
