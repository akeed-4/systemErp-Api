using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

/// <summary>
/// اعتماد طريقة الدفع المختارة في المستند عند الحفظ: الرمز لطريقة فعّالة في جدول طرق الدفع، ونوع الدفع يُشتق من نوعها
/// (الرمز هو المرجع لا النوع المرسل)، والترحيل على حسابها المرتبط. الرمز الفارغ = مستند قديم يُرحَّل بالنوع.
/// </summary>
public static class PaymentMethodRules
{
    /// <summary>نوع الطريقة في الجدول ← نوع الدفع في المستند (الشيك يُرحَّل كتحويل بنكي).</summary>
    public static PaymentMethod MethodOf(string type) => type switch
    {
        "cash" => PaymentMethod.Cash,
        "card" => PaymentMethod.BankCard,
        "credit" => PaymentMethod.Credit,
        _ => PaymentMethod.BankTransfer,
    };

    /// <summary>طريقة الرمز المختار، أو null بلا رمز. يرمي إن لم تكن موجودة أو كانت موقوفة.</summary>
    public static async Task<PaymentMethodItem?> RequireAsync(ErpDbContext db, string? code, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var trimmed = code.Trim();
        var method = await db.Set<PaymentMethodItem>().AsNoTracking().FirstOrDefaultAsync(m => m.Code == trimmed, ct);
        if (method == null || method.Status != "active")
            throw new ValidationFailedException(string.Format(Messages.PaymentMethodNotAvailable, trimmed));
        return method;
    }

    /// <summary>
    /// مستند جديد يدخله المستخدم بدفع فوري (نقد/بنك/بطاقة) بلا دفع متعدد: طريقة الدفع يختارها المستخدم ولا تُفترض.
    /// يُرفض الحفظ بلا رمز ما دامت للمنشأة طريقة تحصيل فعّالة (بلا طرق مؤسَّسة يبقى الترحيل بالنوع كما كان).
    /// مستندات النظام (نقاط البيع، التحويل من مستند آخر، الفوترة الآلية) والمستندات القديمة عند تعديلها لا تمر به.
    /// </summary>
    public static async Task EnsureChosenAsync(ErpDbContext db, PaymentMethod method, string? code, CancellationToken ct)
    {
        if (method is not (PaymentMethod.Cash or PaymentMethod.BankCard or PaymentMethod.BankTransfer)) return;
        await EnsureCodeChosenAsync(db, code, ct);
    }

    /// <summary>كـ <see cref="EnsureChosenAsync"/> لمستند فوري الدفع بطبيعته (سند قبض/صرف يدوي): الرمز مطلوب متى وُجدت طريقة تحصيل فعّالة.</summary>
    public static async Task EnsureCodeChosenAsync(ErpDbContext db, string? code, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(code)) return;
        if (await db.Set<PaymentMethodItem>().AsNoTracking().AnyAsync(m => m.Status == "active" && m.Type != "credit", ct))
            throw new ValidationFailedException(Messages.PaymentMethodChoiceRequired);
    }

    /// <summary>نوع دفع المستند بعد اعتماد رمزه. العربون لا يُحصَّل بطريقة (يُقفل حساب العربونات) فلا يُتحقق من رمزه.</summary>
    public static async Task<PaymentMethod> MethodForAsync(ErpDbContext db, PaymentMethod method, string? code, CancellationToken ct)
    {
        // العربون واستقطاع العقد لا يُحصَّلان بطريقة من الجدول (يُقفلان حساباً محدداً)؛ الاستقطاع يقتصر على فواتير النظام (يفحصه المحرك)
        if (method is PaymentMethod.CustomerDeposit or PaymentMethod.ContractSettlement) return method;
        var chosen = await RequireAsync(db, code, ct);
        return chosen == null ? method : MethodOf(chosen.Type);
    }

    /// <summary>حساب الخزينة لطريقة مختارة (يجب ألا تكون آجلة)؛ بلا رمز = الحساب المرسل.</summary>
    public static async Task<string?> AccountForAsync(ErpDbContext db, string? code, string? fallback, CancellationToken ct)
    {
        var chosen = await RequireAsync(db, code, ct);
        if (chosen == null) return fallback;
        if (chosen.Type == "credit") throw new ValidationFailedException(string.Format(Messages.PaymentMethodNotImmediate, chosen.NameAr));
        return chosen.LinkedAccountCode;
    }

    /// <summary>
    /// كـ <see cref="AccountForAsync"/> بالمعرّف الثابت (docs/accountid-migration): حساب الطريقة المختارة بمعرّفه المرتبط (LinkedAccountId)،
    /// وبلا رمز = الحساب المرسل (<paramref name="fallback"/>) كما أُرسل.
    /// </summary>
    public static async Task<AccountRef?> AccountRefForAsync(ErpDbContext db, string? code, AccountRef? fallback, CancellationToken ct)
    {
        var chosen = await RequireAsync(db, code, ct);
        if (chosen == null) return fallback;
        if (chosen.Type == "credit") throw new ValidationFailedException(string.Format(Messages.PaymentMethodNotImmediate, chosen.NameAr));
        return AccountRef.Of(chosen.LinkedAccountCode, chosen.LinkedAccountId);
    }
}
