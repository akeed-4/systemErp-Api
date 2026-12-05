namespace ERP.Core.Models.Shared;

// تكامل العنوان الوطني (سبل) المركزي: على مستوى المنصة في القاعدة المشتركة (الدليل) وحدها، بلا مرشّح منشأة؛
// كل قراءة تحدد TenantId صراحةً. لا يُحفظ هنا مفتاح الـ API (إعدادات الخادم فقط) ولا أي بيانات عناوين.

/// <summary>إعداد المنصة للتكامل (صف واحد، Id = 1): التشغيل، وموافقة سبل الكتابية، والحدود الافتراضية.</summary>
public class NationalAddressPlatformSettings
{
    public const int SingletonId = 1;
    public int Id { get; set; } = SingletonId;
    /// <summary>تشغيل التكامل على المنصة. لا يصل للمنشآت إلا مع تأكيد موافقة سبل.</summary>
    public bool Enabled { get; set; }
    /// <summary>موافقة سبل الكتابية على الاستخدام المركزي في نظام متعدد المنشآت: شرط وصول المنشآت للخدمة.</summary>
    public bool CommercialApprovalConfirmed { get; set; }
    public string? ApprovalReference { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public string? ApprovalNotes { get; set; }
    /// <summary>الحد الشهري الافتراضي لاستعلامات كل منشأة (ما لم يُحدَّد لها حد خاص).</summary>
    public int DefaultMonthlyQuota { get; set; } = 100;
    /// <summary>نسبة الاستهلاك التي يظهر عندها التنبيه.</summary>
    public int AlertThresholdPercent { get; set; } = 80;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedByName { get; set; }
}

/// <summary>إعداد المنشأة للتكامل: اختيارها التفعيل، وحدها الخاص، وإيقاف المنصة لها.</summary>
public class NationalAddressTenantSettings
{
    public Guid TenantId { get; set; }
    /// <summary>المنشأة فعّلت الخدمة من إعداداتها (اختياري، معطّل افتراضياً).</summary>
    public bool Enabled { get; set; }
    /// <summary>حد شهري خاص تحدده المنصة؛ فارغ = الافتراضي.</summary>
    public int? MonthlyQuota { get; set; }
    /// <summary>إيقاف من إدارة المنصة.</summary>
    public bool Suspended { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// استهلاك المنشأة اليومي: الطلبات الفعلية لسبل (تُحتسب من الحد)، والنتائج من التخزين المؤقت، والإخفاقات، والمرفوض قبل الإرسال
/// (الحد أو الانشغال أو انقطاع الخدمة). TenantId = Guid.Empty لاختبارات مدير المنصة.
/// </summary>
public class NationalAddressUsageDay
{
    public Guid TenantId { get; set; }
    public DateTime Day { get; set; }
    public int Requests { get; set; }
    public int CacheHits { get; set; }
    public int Failures { get; set; }
    public int Rejected { get; set; }
    public DateTime LastAt { get; set; }
}
