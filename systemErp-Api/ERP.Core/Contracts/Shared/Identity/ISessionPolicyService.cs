namespace ERP.Core.Contracts.Shared;

/// <summary>
/// سياسة «الدخول من جهاز واحد لكل مستخدم» والتحقق من الجلسة على الخادم: الـ JWT يحمل معرّف الجلسة (sid)، والمستخدم يحمل
/// معرّف جلسته النشطة الوحيدة؛ عند تفعيل السياسة يُرفض كل طلب برمز جلسة استُبدلت بدخول أحدث.
/// </summary>
public interface ISessionPolicyService
{
    /// <summary>السياسة الفعلية للمنشأة: اختيارها إن سمحت المنصة بالتخصيص، وإلا السياسة الافتراضية للمنصة.</summary>
    Task<bool> IsSingleSessionEnabledAsync(Guid tenantId, CancellationToken ct = default);

    /// <summary>الطلب الحالي من الجلسة النشطة للمستخدم، أو السياسة معطلة لمنشأته. غير المصادَق يُعدّ صالحاً (يحسمه التفويض).</summary>
    Task<bool> IsCurrentSessionValidAsync(CancellationToken ct = default);

    /// <summary>تسجيل الخروج: يُنهي الجلسة إن كانت هي النشطة فقط، فلا يمس جلسة أحدث على جهاز آخر.</summary>
    Task EndCurrentSessionAsync(CancellationToken ct = default);

    /// <summary>يُسقط السياسة المحفوظة مؤقتاً لمنشأة (أو لكل المنشآت حين تتغير سياسة المنصة).</summary>
    void Invalidate(Guid? tenantId = null);
}
