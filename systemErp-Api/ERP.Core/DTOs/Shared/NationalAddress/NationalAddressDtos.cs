namespace ERP.Core.DTOs.Shared;

/// <summary>نتيجة استعلام العنوان الوطني كما تصل للواجهة. فشل سبل لا يكون استثناءً أبداً: الحالة تشرحه ويكمل المستخدم يدوياً.</summary>
public static class NationalAddressStatuses
{
    public const string Ok = "ok";
    public const string NotFound = "not_found";
    /// <summary>الخدمة لا تجيب أو رفضت (انقطاع، مهلة، خطأ خادم، حد المنصة لدى سبل).</summary>
    public const string Unavailable = "unavailable";
    /// <summary>حد الطلبات في الدقيقة/الأسبوع على المنصة.</summary>
    public const string Throttled = "throttled";
    /// <summary>الحد الشهري للمنشأة.</summary>
    public const string QuotaExceeded = "quota_exceeded";
    /// <summary>غير مهيأ أو غير مفعّل للمنصة أو للمنشأة أو بانتظار موافقة سبل.</summary>
    public const string Disabled = "disabled";
    /// <summary>عملية بلا توصيف رسمي منشور (البحث بالعنوان المختصر).</summary>
    public const string NotSupported = "not_supported";
}

/// <summary>سبب تعطّل الخدمة للمنشأة.</summary>
public static class NationalAddressDisabledReasons
{
    public const string NotConfigured = "not_configured";
    public const string PlatformDisabled = "platform_disabled";
    public const string AwaitingApproval = "awaiting_approval";
    public const string TenantDisabled = "tenant_disabled";
    public const string Suspended = "suspended";
}

/// <summary>عنوان من سبل (حقول Address الموثقة: BuildingNumber, Street, District, City, PostCode, AdditionalNumber, RegionName، والإحداثيات).</summary>
public class NationalAddressDto
{
    public string? BuildingNo { get; set; }
    public string? Street { get; set; }
    public string? District { get; set; }
    public string? City { get; set; }
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    /// <summary>سطرا العنوان كما يعيدهما سبل (Address1/Address2).</summary>
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
}

public class NationalAddressResultDto
{
    public string Status { get; set; } = NationalAddressStatuses.Ok;
    /// <summary>سبب التعطّل (<see cref="NationalAddressDisabledReasons"/>) حين Status = disabled.</summary>
    public string? Reason { get; set; }
    public string? Message { get; set; }
    /// <summary>للتحقق: هل العنوان موجود (addressfound).</summary>
    public bool? Found { get; set; }
    public List<NationalAddressDto> Addresses { get; set; } = new();
    public bool FromCache { get; set; }
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>التحقق الموثق: رقم المبنى والرمز البريدي والرقم الإضافي.</summary>
public class NationalAddressVerifyRequestDto
{
    public string? BuildingNo { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
}

/// <summary>البحث بالحقول (Fixed Search) أو بالنص (Free Text Search حين Text).</summary>
public class NationalAddressSearchRequestDto
{
    public string? Text { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? Street { get; set; }
    public string? BuildingNo { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
    public int Page { get; set; } = 1;
}

public class NationalAddressGeocodeRequestDto
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}

/// <summary>حالة الخدمة للمنشأة الحالية (يُعرض بها زر التحقق والبحث أو يُخفى).</summary>
public class NationalAddressTenantStatusDto
{
    public bool Available { get; set; }
    public string? Reason { get; set; }
    public string? Message { get; set; }
    public bool Enabled { get; set; }
    public bool Suspended { get; set; }
    public int MonthlyQuota { get; set; }
    public int UsedThisMonth { get; set; }
    public bool NearLimit { get; set; }
    /// <summary>البحث بالعنوان المختصر: غير متاح حتى يصل توصيف سبل الرسمي.</summary>
    public bool ShortAddressLookupSupported { get; set; }
}

public class NationalAddressTenantSettingsRequestDto
{
    public bool Enabled { get; set; }
}

/// <summary>نتيجة تحقق عنوان عميل محفوظ: حالة العنوان بعد التحقق ونتيجة الاستعلام.</summary>
public class NationalAddressLocationVerifyDto
{
    public NationalAddressResultDto Result { get; set; } = new();
    public string VerificationStatus { get; set; } = "unverified";
    public DateTime? VerifiedAt { get; set; }
}

// ---------- لوحة المنصة ----------

public class NationalAddressPlatformOverviewDto
{
    /// <summary>مفتاح الـ API مضبوط في إعدادات الخادم (لا يُعاد المفتاح نفسه أبداً).</summary>
    public bool Configured { get; set; }
    public string? Host { get; set; }
    public bool Enabled { get; set; }
    public bool CommercialApprovalConfirmed { get; set; }
    public string? ApprovalReference { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public string? ApprovalNotes { get; set; }
    public int DefaultMonthlyQuota { get; set; }
    public int AlertThresholdPercent { get; set; }
    public int MaxPerMinute { get; set; }
    public int MaxPerWeek { get; set; }
    public int CacheHours { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }

    public int RequestsLast7Days { get; set; }
    public int RequestsThisMonth { get; set; }
    public int RequestsTotal { get; set; }
    public int CacheHitsThisMonth { get; set; }
    public int FailuresThisMonth { get; set; }
    public int RejectedThisMonth { get; set; }
    public int TenantsEnabled { get; set; }
    public int TenantsNearLimit { get; set; }
    public int TenantsAtLimit { get; set; }
    public bool BreakerOpen { get; set; }
    public DateTime? BreakerUntil { get; set; }
    public string? LastError { get; set; }
    public DateTime? LastErrorAt { get; set; }
    public List<NationalAddressMonthPointDto> Months { get; set; } = new();
}

public class NationalAddressMonthPointDto
{
    public string Month { get; set; } = string.Empty;
    public int Requests { get; set; }
    public int CacheHits { get; set; }
    public int Failures { get; set; }
    public int Rejected { get; set; }
}

public class NationalAddressPlatformSettingsRequestDto
{
    public bool Enabled { get; set; }
    public bool CommercialApprovalConfirmed { get; set; }
    public string? ApprovalReference { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public string? ApprovalNotes { get; set; }
    public int DefaultMonthlyQuota { get; set; } = 100;
    public int AlertThresholdPercent { get; set; } = 80;
}

public class NationalAddressTenantUsageRowDto
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public bool Enabled { get; set; }
    public bool Suspended { get; set; }
    public int? CustomQuota { get; set; }
    public int MonthlyQuota { get; set; }
    public int UsedThisMonth { get; set; }
    public int CacheHitsThisMonth { get; set; }
    public int FailuresThisMonth { get; set; }
    public int RejectedThisMonth { get; set; }
    public int TotalRequests { get; set; }
    public DateTime? LastRequestAt { get; set; }
    public int UsagePercent { get; set; }
    /// <summary>none | near | reached.</summary>
    public string Alert { get; set; } = "none";
}

public class NationalAddressTenantQuotaRequestDto
{
    /// <summary>فارغ = الافتراضي للمنصة.</summary>
    public int? MonthlyQuota { get; set; }
    public bool Suspended { get; set; }
}
