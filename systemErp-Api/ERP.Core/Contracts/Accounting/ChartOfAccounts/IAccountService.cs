using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Shared;

namespace ERP.Core.Contracts.Accounting;

public interface IAccountService : ICrudService<AccountDto, CreateAccountDto, UpdateAccountDto>
{
    /// <summary>شجرة الحسابات كاملة (مع الأبناء) لعرضها في الواجهة.</summary>
    Task<List<AccountDto>> GetTreeAsync(CancellationToken ct = default);
    Task<AccountDto> GetByCodeAsync(string code, CancellationToken ct = default);
    /// <summary>
    /// رمز الحساب المتوقع التالي تحت مجموعة النقدية <paramref name="parentCode"/> (البنوك 110 ← 1101، 1102، 1103...، الصناديق 111 ← 1111، 1112...)
    /// بلا صرف، للعرض في نوافذ الإضافة؛ null لأب لا يُرقَّم آلياً. الرمز الفعلي يُصرف عند الحفظ بإرسال رمز فارغ.
    /// </summary>
    Task<string?> PeekTreasuryCodeAsync(string parentCode, CancellationToken ct = default);
    /// <summary>ينشئ حساباً فرعياً تلقائياً لعميل/مورد/بنك تحت الحساب الأب (112 / 211 / البنوك 110، أو 111 قبل الفصل) ويُرجع كوده. آمن للتكرار.</summary>
    Task<string> EnsureLinkedAccountAsync(LinkedEntityType type, Guid entityId, string nameAr, string nameEn, CancellationToken ct = default);
    /// <summary>
    /// مثل السابق، و<paramref name="requestedCode"/> (غير فارغ) رمز اختاره المستخدم: يُحفظ كما هو بعد التحقق (أرقام، غير مستخدم،
    /// تحت مجموعة الكيان أو أحد فروعها)، وأبوه أطول حساب قائم رمزه بادئة له.
    /// </summary>
    Task<string> EnsureLinkedAccountAsync(LinkedEntityType type, Guid entityId, string nameAr, string nameEn, string? requestedCode, CancellationToken ct = default);
    /// <summary>
    /// ينشئ حساباً فرعياً مرتبطاً بكيان تحت الحساب الأب <paramref name="parentCode"/> (يرث نوعه وطبيعته وعملته وسياسة مراكز التكلفة)
    /// برقم مركزي لا يعيد أرقام المحذوف، ويُرجع معرّفه ورمزه. يُستدعى داخل معاملة الكيان.
    /// </summary>
    /// <summary>
    /// هل يمكن إضافة حساب فرعي تحت الحساب دون كسر ما يرحّل عليه؟ نعم إن كان تجميعياً (له فروع)، أو بلا استخدام مباشر:
    /// لا قيود عليه، ولا أصل ثابت يشير إليه، ولا إعداد حسابات أو طريقة دفع تستخدمه (المحرك يرفض الترحيل على حساب أب).
    /// </summary>
    Task<bool> CanHoldSubAccountsAsync(string code, CancellationToken ct = default);
    /// <summary>
    /// تغيير رمز الحساب المرتبط بعميل/مورد/بنك من شاشة الكيان (يُستدعى داخل معاملة تعديله): الفارغ أو المطابق للحالي لا يغيّر شيئاً.
    /// يُسمح فقط إن كان الحساب مملوكاً للكيان بلا قيود ولا سجلات تستخدم رمزه، والرمز الجديد غير مستخدم وتحت مجموعة الكيان؛
    /// فيُعاد ترقيم الحساب نفسه (يبقى الارتباط). لا يُستبدل بحساب قائم آخر. يُرجع رمز الحساب الذي يُحفظ على الكيان.
    /// </summary>
    Task<string?> ChangeLinkedAccountCodeAsync(LinkedEntityType type, Guid entityId, string? currentCode, string? requestedCode, CancellationToken ct = default);
    Task<(Guid Id, string Code)> CreateLinkedChildAccountAsync(string parentCode, LinkedEntityType type, Guid entityId, string nameAr, string nameEn, CancellationToken ct = default);

    /// <summary>فحص حسابات فئات الأصول الثابتة (121) وحسابي إهلاك كل منها، والحسابات القابلة للربط اليدوي. لا يكتب شيئاً.</summary>
    Task<FixedAssetAccountsReportDto> FixedAssetAccountsReportAsync(CancellationToken ct = default);
    /// <summary>ينشئ حسابي الإهلاك الناقصين لكل فئة قائمة (لا يكرر ولا يمس الأرصدة أو القيود).</summary>
    Task<FixedAssetAccountsReportDto> EnsureFixedAssetAccountsAsync(CancellationToken ct = default);
    /// <summary>يربط حساباً قائماً تحت مجمع الإهلاك و/أو مصروف الإهلاك بفئة أصل.</summary>
    Task<FixedAssetAccountsReportDto> LinkFixedAssetAccountsAsync(LinkFixedAssetAccountsRequest request, CancellationToken ct = default);
}
