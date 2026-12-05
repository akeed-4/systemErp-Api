namespace ERP.Core.Models.Shared;

/// <summary>
/// معرّف طلب إنشاء مستند (يولّده النموذج عند فتحه ويرسله مع كل محاولة حفظ): إعادة الطلب نفسه بعد انقطاع الاتصال
/// تُرجع المستند الذي أُنشئ أول مرة بدل إنشاء نسخة ثانية. فريد لكل منشأة ونطاق (نوع المستند).
/// </summary>
public class IdempotencyRecord : BaseEntity
{
    /// <summary>نوع المستند: اسم جدول الفاتورة/المرتجع، أو voucher، أو journal_entry.</summary>
    public string Scope { get; set; } = string.Empty;
    public Guid Key { get; set; }
    /// <summary>المستند المنشأ؛ يُضبط داخل معاملة الإنشاء نفسها قبل تأكيدها.</summary>
    public Guid? DocumentId { get; set; }
}
