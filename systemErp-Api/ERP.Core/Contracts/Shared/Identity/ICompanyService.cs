using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Shared;

/// <summary>المنشأة (Company) الحالية وإعدادات الربط الإلكتروني.</summary>
public interface ICompanyService
{
    Task<TenantDto> GetCurrentAsync(CancellationToken ct = default);
    Task<TenantDto> UpdateAsync(UpdateTenantDto request, CancellationToken ct = default);
    Task<TenantDto> UpdateZatcaConfigAsync(UpdateZatcaConfigDto request, CancellationToken ct = default);
    /// <summary>الإرسال التلقائي للهيئة وحده (الخيار الافتراضي «إرسال للهيئة» في فواتير البيع)، بلا مساس ببقية إعدادات الربط.</summary>
    Task<TenantDto> SetZatcaAutoSendAsync(bool enabled, CancellationToken ct = default);
    Task<ZatcaConnectionTestResultDto> TestZatcaConnectionAsync(CancellationToken ct = default);
    /// <summary>سياسة الدخول من جهاز واحد للمنشأة الحالية ضمن حدود سياسة المنصة.</summary>
    Task<SessionPolicyDto> GetSessionPolicyAsync(CancellationToken ct = default);
    Task<SessionPolicyDto> SetSessionPolicyAsync(UpdateSessionPolicyDto request, CancellationToken ct = default);
}
