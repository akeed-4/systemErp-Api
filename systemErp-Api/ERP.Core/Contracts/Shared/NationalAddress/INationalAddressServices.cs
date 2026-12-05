using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Shared;

/// <summary>نتيجة مزوّد العنوان الوطني الخام (قبل الحدود والتخزين المؤقت).</summary>
public enum NationalAddressProviderOutcome
{
    Ok = 1,
    NotFound = 2,
    /// <summary>انقطاع أو مهلة أو خطأ خادم أو استجابة غير مفهومة.</summary>
    Failed = 3,
    /// <summary>403 من سبل: بلوغ حد الاشتراك.</summary>
    PlatformLimit = 4,
    /// <summary>401 من سبل: مفتاح مرفوض.</summary>
    Unauthorized = 5,
}

public sealed class NationalAddressProviderResult
{
    public NationalAddressProviderOutcome Outcome { get; init; }
    /// <summary>للتحقق: addressfound.</summary>
    public bool? Found { get; init; }
    public List<NationalAddressDto> Addresses { get; init; } = new();
    /// <summary>وصف تقني قصير بلا أسرار (لا رابط ولا مفتاح) للوحة المنصة.</summary>
    public string? Error { get; init; }
}

/// <summary>
/// مزوّد العنوان الوطني: سبل (Saudi Post | SPL) بالعمليات الموثقة في بوابة المطورين فقط (التحقق، البحث بالحقول، البحث بالنص،
/// العنوان من الإحداثيات). لا يعرف المنشآت ولا الحدود؛ يُستدعى من خدمة التكامل وحدها.
/// </summary>
public interface INationalAddressProvider
{
    /// <summary>مفتاح الـ API مضبوط في إعدادات الخادم.</summary>
    bool Configured { get; }
    Task<NationalAddressProviderResult> VerifyAsync(string buildingNo, string postalCode, string additionalNo, CancellationToken ct = default);
    Task<NationalAddressProviderResult> SearchAsync(NationalAddressSearchRequestDto request, CancellationToken ct = default);
    Task<NationalAddressProviderResult> FreeTextAsync(string text, int page, CancellationToken ct = default);
    Task<NationalAddressProviderResult> GeocodeAsync(decimal latitude, decimal longitude, CancellationToken ct = default);
}

/// <summary>
/// تكامل العنوان الوطني للمنشأة الحالية (NationalAddressIntegration): يمرّر طلبات المنشأة عبر الخادم بمفتاح المنصة، ويحتسب استهلاكها
/// ويفرض حدها، ويخزّن النتائج مؤقتاً. لا يرمي استثناءً لفشل سبل: الحالة في النتيجة، والمستندات تُحفظ بلا اعتماد عليه.
/// </summary>
public interface INationalAddressService
{
    Task<NationalAddressTenantStatusDto> StatusAsync(CancellationToken ct = default);
    Task<NationalAddressTenantStatusDto> SetEnabledAsync(bool enabled, CancellationToken ct = default);
    Task<NationalAddressResultDto> VerifyAsync(NationalAddressVerifyRequestDto request, CancellationToken ct = default);
    Task<NationalAddressResultDto> SearchAsync(NationalAddressSearchRequestDto request, CancellationToken ct = default);
    Task<NationalAddressResultDto> GeocodeAsync(NationalAddressGeocodeRequestDto request, CancellationToken ct = default);
    /// <summary>البحث بالعنوان المختصر: بلا توصيف رسمي منشور بعد، فيعيد not_supported دون أي اتصال.</summary>
    NationalAddressResultDto LookupShortAddress(string? shortAddress);
    /// <summary>تحقق عنوان عميل محفوظ وتسجيل حالته وتاريخ آخر تحقق.</summary>
    Task<NationalAddressLocationVerifyDto> VerifyCustomerLocationAsync(Guid customerId, Guid locationId, CancellationToken ct = default);
}

/// <summary>لوحة مدير المنصة: الإعداد، والموافقة، والحدود، والاستهلاك لكل منشأة (القاعدة المشتركة وحدها).</summary>
public interface IPlatformNationalAddressService
{
    Task<NationalAddressPlatformOverviewDto> OverviewAsync(CancellationToken ct = default);
    Task<NationalAddressPlatformOverviewDto> UpdateSettingsAsync(NationalAddressPlatformSettingsRequestDto request, CancellationToken ct = default);
    Task<List<NationalAddressTenantUsageRowDto>> TenantsAsync(string? month, CancellationToken ct = default);
    Task<NationalAddressTenantUsageRowDto> UpdateTenantAsync(Guid tenantId, NationalAddressTenantQuotaRequestDto request, CancellationToken ct = default);
    /// <summary>اختبار اتصال من مدير المنصة (يُحتسب على المنصة لا على منشأة، ولا يشترط الموافقة).</summary>
    Task<NationalAddressResultDto> TestAsync(NationalAddressVerifyRequestDto request, CancellationToken ct = default);
}
