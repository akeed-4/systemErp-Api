using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using ERP.Service.Services.Shared.Text;

namespace ERP.Service.Services.Accounting;

/// <summary>يحوّل طريقة الدفع إلى حساب خزينة/بنك: حساب طريقة الدفع المُعرَّفة إن وُجد وإلا الصندوق/البنك الافتراضي.</summary>
public static class TreasuryResolver
{
    /// <param name="depositsAccount">حساب عربونات العملاء من إعدادات المعرض؛ فارغ = الافتراضي.</param>
    /// <param name="code">رمز طريقة دفع مختارة من جدول طرق الدفع: حسابها المرتبط يُقدَّم على الاختيار بالنوع.</param>
    /// <param name="siteCash">صندوق الموقع: النقد بلا طريقة دفع مختارة صراحةً يُقيَّد عليه بدل الصندوق العام.</param>
    /// <param name="systemCodes">الرموز الحالية لحسابات النظام (<see cref="SystemAccounts.MapAsync"/>) للافتراضيات؛ null = الرموز الافتراضية.</param>
    public static string Resolve(PaymentMethod method, IReadOnlyList<PaymentMethodItem> configured, string? depositsAccount = null, string? code = null,
        string? siteCash = null, IReadOnlyDictionary<string, string>? systemCodes = null)
        => ResolveRef(method, configured, AccountRef.Of(depositsAccount, null), code, AccountRef.Of(siteCash, null), systemCodes, null).Code;

    /// <summary>
    /// كـ <see cref="Resolve"/> لكن بالمعرّف الثابت من مصدره (docs/accountid-migration، المرحلة 4ب): حساب طريقة الدفع (LinkedAccountId)،
    /// أو صندوق الموقع، أو حساب العربون، أو حساب النظام المربوط (<paramref name="systemIds"/>).
    /// </summary>
    public static AccountRef ResolveRef(PaymentMethod method, IReadOnlyList<PaymentMethodItem> configured, AccountRef? depositsAccount = null, string? code = null,
        AccountRef? siteCash = null, IReadOnlyDictionary<string, string>? systemCodes = null, IReadOnlyDictionary<string, Guid>? systemIds = null)
    {
        AccountRef System(string defaultCode)
            => new(systemCodes?.GetValueOrDefault(defaultCode) ?? defaultCode, systemIds != null && systemIds.TryGetValue(defaultCode, out var id) ? id : null);
        // استقطاع عقد: الرمز هو حساب الاستقطاع نفسه (محتجزات/غرامات/خصومات) يحدده النظام عند إنشاء فاتورة المستخلص
        if (method == PaymentMethod.ContractSettlement)
            return string.IsNullOrWhiteSpace(code) ? throw new ValidationFailedException(Messages.InvalidPaymentMethod) : new AccountRef(code.Trim());
        if (method != PaymentMethod.CustomerDeposit && !string.IsNullOrWhiteSpace(code))
        {
            var chosen = configured.FirstOrDefault(m => m.Code == code && m.Status == "active" && !string.IsNullOrEmpty(m.LinkedAccountCode));
            // طريقة نقدية على الصندوق العام في موقع له صندوقه: صندوق الموقع. طريقة على صندوق/بنك آخر محدد تبقى كما اختيرت
            if (chosen != null && !(method == PaymentMethod.Cash && siteCash != null
                    && chosen.LinkedAccountCode == ResolveRef(PaymentMethod.Cash, configured, systemCodes: systemCodes, systemIds: systemIds).Code))
                return new(chosen.LinkedAccountCode, chosen.LinkedAccountId);
        }
        if (method == PaymentMethod.Cash && siteCash != null) return siteCash.Value;
        if (method == PaymentMethod.CustomerDeposit) return depositsAccount ?? System(DefaultAccounts.CustomerDeposits);
        var type = method switch
        {
            PaymentMethod.Cash => "cash",
            PaymentMethod.BankCard => "card",
            PaymentMethod.BankTransfer => "bank",
            _ => "credit",
        };
        // الافتراضي للنوع: أقدم طريقة فعّالة منه (ثم بالرمز)، فطريقة صندوق تُنشأ لاحقاً (CashBoxPaymentMethods) لا تغيّر حساب النقد الافتراضي
        var match = configured.Where(m => m.Status == "active" && m.Type == type && !string.IsNullOrEmpty(m.LinkedAccountCode))
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Code, StringComparer.Ordinal).FirstOrDefault();
        if (match != null) return new(match.LinkedAccountCode, match.LinkedAccountId);
        return method == PaymentMethod.Cash ? System(DefaultAccounts.Cash) : System(DefaultAccounts.DefaultBank);
    }
}
