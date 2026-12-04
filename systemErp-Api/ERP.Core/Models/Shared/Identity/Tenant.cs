
namespace ERP.Core.Models.Shared;

public class Tenant : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string VatNumber { get; set; } = string.Empty;       // 15 digits
    public string CrNumber { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = "Riyadh";
    public string Country { get; set; } = "SA";
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Currency { get; set; } = "SAR";
    public string? LogoUrl { get; set; }
    public string FinancialYearStart { get; set; } = "01-01";
    public string FinancialYearEnd { get; set; } = "12-31";
    public bool IsActive { get; set; } = true;
    /// <summary>الدفاتر مقفلة حتى هذا التاريخ شاملاً: لا قيد ولا حركة مخزون بتاريخ داخل الفترة المقفلة.</summary>
    public DateTime? BooksLockedThrough { get; set; }
    /// <summary>عرض المستندات في القوائم: site = مستندات موقع الجلسة | user = مستندات المستخدم نفسه.</summary>
    public string DocumentVisibility { get; set; } = "site";
    /// <summary>ترقيم المستندات: tenant = تسلسل واحد للمنشأة | warehouse = لكل موقع (برمزه) | user = لكل مستخدم (برمزه). بيانات العملاء والموردين والبنوك تبقى للمنشأة.</summary>
    public string DocumentNumberingScope { get; set; } = "tenant";
    /// <summary>المنطقة الزمنية للمنشأة (IANA)؛ منها «اليوم» ووقت الحضور الميداني.</summary>
    public string TimeZoneId { get; set; } = "Asia/Riyadh";
    /// <summary>مراجعة موقع التوصيل إلزامية قبل خروج البيان المتتبَّع (معطّل افتراضياً).</summary>
    public bool RequireDeliveryLocationReview { get; set; }
    /// <summary>
    /// سياسة الدخول من جهاز واحد لكل مستخدم: true/false اختيار المنشأة، وفارغ = سياسة المنصة الافتراضية.
    /// اختيار المنشأة لا يُعتمد إلا إن سمحت المنصة بالتخصيص (PlatformSetting Security.*).
    /// </summary>
    public bool? SingleSessionPerUser { get; set; }
    /// <summary>النشاط الرئيسي (مفتاح BusinessActivity): يحدد قالب الدليل عند التأسيس. فارغ = منشأة أُسست قبل القوالب.</summary>
    public string? ActivityKey { get; set; }

    public ZatcaConfig ZatcaConfig { get; set; } = new();
}
