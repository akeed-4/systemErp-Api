using System.Collections.Concurrent;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// رصد أسطر الترحيل التي وصلت المحرك بالرمز وحده بلا معرّف حساب (docs/accountid-migration، المرحلة 4ب). معطّل افتراضياً (لا أثر في الإنتاج)؛
/// تفعّله الاختبارات لتثبت أن مسارات المستندات تمرّر <c>AccountId</c> من مصدره. السلوك لا يتغير: المحرك يحل الرمز كما كان.
/// </summary>
public static class PostingDiagnostics
{
    public static volatile bool Enabled;

    private static readonly ConcurrentDictionary<Guid, ConcurrentQueue<string>> CodeOnly = new();

    internal static void RecordCodeOnly(Guid tenantId, string? sourceType, IEnumerable<string> codes)
    {
        if (!Enabled) return;
        var queue = CodeOnly.GetOrAdd(tenantId, _ => new ConcurrentQueue<string>());
        var file = Environment.GetEnvironmentVariable("ERP_POSTING_DIAG_FILE");
        var caller = file != null ? Caller() : null;
        foreach (var code in codes)
        {
            queue.Enqueue($"{sourceType ?? "manual"}:{code}");
            if (file != null) lock (CodeOnly) File.AppendAllText(file, $"{sourceType ?? "manual"}\t{code}\t{caller}{Environment.NewLine}");
        }
    }

    /// <summary>أقرب خدمة خارج المحرك بنت السطر (لملف الرصد فقط).</summary>
    private static string Caller()
    {
        var frames = new System.Diagnostics.StackTrace(false).GetFrames();
        var names = frames.Select(f => f.GetMethod()?.DeclaringType).OfType<Type>()
            .Select(t => t.DeclaringType != null && t.Name.Contains('<') ? $"{t.DeclaringType.Name}.{t.Name.Split('>')[0].TrimStart('<')}" : t.Name)
            .Where(n => !n.StartsWith(nameof(PostingDiagnostics)) && !n.StartsWith(nameof(AccountingPostingService)) && !n.StartsWith("AsyncMethodBuilder")
                        && !n.StartsWith("AsyncTaskMethodBuilder") && !n.StartsWith("ExecutionContext") && !n.StartsWith("AsyncStateMachineBox"))
            .Distinct().Take(3);
        return string.Join(" < ", names);
    }

    /// <summary>أسطر بالرمز وحده رُحّلت لمنشأة (المصدر:الرمز).</summary>
    public static IReadOnlyList<string> CodeOnlyLines(Guid tenantId)
        => CodeOnly.TryGetValue(tenantId, out var queue) ? queue.ToList() : new List<string>();
}
