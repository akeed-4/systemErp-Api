namespace ERP.Core.DTOs.Accounting.Sales;

public class ZatcaScheduleRequestDto
{
    public List<Guid> InvoiceIds { get; set; } = new();
    public bool AllUnsent { get; set; }
    public int? DelayHours { get; set; }
    public string? DailyTime { get; set; }
}

public class ZatcaScheduleResultDto
{
    public int ScheduledCount { get; set; }
    public DateTime ScheduledAtUtc { get; set; }
}

public class ZatcaBatchSendRequestDto
{
    public List<Guid> InvoiceIds { get; set; } = new();
}
