using ERP.Core.DTOs.Shared;

namespace ERP.Core.DTOs.Accounting;

public class CreateReturnInvoiceRequestDto
{
    /// <summary>معرّف طلب الإنشاء يولّده النموذج عند فتحه ويعيد إرساله مع كل محاولة: إعادة الطلب نفسه تُرجع المستند الأول ولا تُنشئ نسخة ثانية (AUD-04).</summary>
    public Guid? ClientRequestId { get; set; }

    public Guid OriginalInvoiceId { get; set; }
    public string ReturnReason { get; set; } = string.Empty;
    /// <summary>رقم المرتجع اليدوي (إن كان نوع المرتجع مضبوطاً يدوياً).</summary>
    public string? ManualNumber { get; set; }
    /// <summary>داخلي: مرتجع ينشئه النظام (نقاط البيع) فيبقى ترقيمه تلقائياً.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool SystemGenerated { get; set; }
    /// <summary>طريقة رد المبلغ (فارغ = نفس طريقة دفع الفاتورة الأصلية).</summary>
    public PaymentMethod? RefundPaymentMethod { get; set; }
    /// <summary>رمز طريقة الرد المؤسَّسة (يُرحَّل على حسابها) مع RefundPaymentMethod.</summary>
    public string? RefundPaymentMethodCode { get; set; }
    /// <summary>
    /// الرد بأكثر من طريقة (يُقدَّم على RefundPaymentMethod): المبالغ تُوزَّع بنسبتها على إجمالي المرتجع المحسوب في السرفر،
    /// والكسر على آخر سطر، وكل سطر يُرحَّل على حساب طريقته.
    /// </summary>
    public List<InvoicePaymentSplitDto> RefundSplits { get; set; } = new();
    /// <summary>الأصناف والكميات المرتجعة. يفضّل تحديد سطر الأصل عند تكرار الصنف. فارغ = مرتجع كلي.</summary>
    public List<ReturnLineDto> Lines { get; set; } = new();
    /// <summary>فاتورة سيارات: المركبات المرتجعة (فارغ = كل ما لم يُرجَع منها).</summary>
    public List<Guid> VehicleIds { get; set; } = new();
    /// <summary>تاريخ المرتجع (فارغ = الآن).</summary>
    public DateTime? ReturnDate { get; set; }
    /// <summary>ملاحظات المرتجع (تُضاف إلى سبب الإرجاع في سجل المستند).</summary>
    public string? Notes { get; set; }
    /// <summary>
    /// المعاينة فقط: مرتجع يُعدَّل لا تُحسب كمياته وسياراته «مرتجعة من قبل»، فيظهر متبقي الأصل كما يراه التعديل.
    /// الإنشاء يتجاهله، والتعديل يستثني المرتجع بمعرّفه في المسار.
    /// </summary>
    public Guid? ExcludeReturnId { get; set; }
}
