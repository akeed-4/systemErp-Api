namespace ERP.Core.DTOs.Accounting;

public partial class CreateJournalEntryDto
{
    /// <summary>معرّف طلب الإنشاء يولّده النموذج عند فتحه ويعيد إرساله مع كل محاولة: إعادة الطلب نفسه تُرجع القيد الأول ولا تُنشئ نسخة ثانية (AUD-04).</summary>
    public Guid? ClientRequestId { get; set; }

    public string? Module { get; set; }
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;
    public string? SourceType { get; set; }
    public Guid? SourceReferenceId { get; set; }
    public List<JournalEntryLineDto> Lines { get; set; } = new();
}
