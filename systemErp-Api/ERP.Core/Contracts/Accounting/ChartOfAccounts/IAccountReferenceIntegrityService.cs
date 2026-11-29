using ERP.Core.DTOs.Accounting;

namespace ERP.Core.Contracts.Accounting;

/// <summary>فحص سلامة مراجع الحسابات (الرمز ↔ المعرّف) للمنشأة الحالية. لا يغيّر رصيداً ولا مبلغاً ولا ينشئ قيداً.</summary>
public interface IAccountReferenceIntegrityService
{
    /// <summary>آخر نتيجة محفوظة.</summary>
    Task<AccountReferenceIntegrityReport> GetAsync(CancellationToken ct = default);
    /// <summary>يملأ المعرّفات الفارغة التي رمزها يطابق حساباً في المنشأة، ثم يعيد بناء قائمة المشاكل ويعيدها.</summary>
    Task<AccountReferenceIntegrityReport> RunAsync(CancellationToken ct = default);
}
