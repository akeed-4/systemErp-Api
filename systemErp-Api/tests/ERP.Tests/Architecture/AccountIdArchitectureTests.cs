using System.Text.RegularExpressions;

namespace ERP.Tests;

/// <summary>
/// إغلاق الاعتماد على رمز الحساب كمفتاح ربط (docs/accountid-migration، المرحلة 7) بفحص مصدر خدمات الخادم:
/// <list type="bullet">
/// <item>ثابت رمز من <c>DefaultAccounts</c> لا يُستخدم حساباً في التشغيل إلا عبر <c>SystemAccounts</c> (حساب النظام المربوط بمعرّفه).</item>
/// <item>لا تصنيف حسابات ببداية رمز رقمي (<c>Code.StartsWith("52")</c>): التصنيف من <c>Account.StatementSection</c> والشجرة الفعلية.</item>
/// <item>لا بحث ولا تجميع على لقطة الرمز في سطر القيد من جدوله مباشرة: <c>LedgerLines.Current</c> أو <c>AccountId</c>.</item>
/// </list>
/// </summary>
public class AccountIdArchitectureTests
{
    private static string ServiceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "ERP.Service"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "ERP.Service", "Services");
    }

    private static IEnumerable<(string File, int Line, string Text)> Lines(params string[] excludedFiles)
        => Directory.EnumerateFiles(ServiceRoot(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !excludedFiles.Any(x => f.EndsWith(x, StringComparison.OrdinalIgnoreCase)))
            .SelectMany(f => File.ReadAllLines(f).Select((text, i) => (Path.GetFileName(f), i + 1, text)))
            .Where(x => !x.Item3.TrimStart().StartsWith("//"));

    /// <summary>ملفات تعرّف الشجرة الافتراضية ومفاتيحها (الرمز الافتراضي اسم مفتاح هناك لا حساب).</summary>
    private static readonly string[] SeedFiles =
    {
        "DefaultAccounts.cs", "SystemAccounts.cs", "AccountSemanticKeys.cs", "ChartTemplateSeed.cs", "TenantProvisioningService.cs",
    };

    [Fact]
    public void Default_account_constants_are_resolved_through_system_account_bindings()
    {
        var allowedUse = new Regex(@"SystemAccounts\.(Code|CodeAsync|CodesAsync|KeyOf)\(|SystemCode\(|System\(DefaultAccounts|EnsureAsync\(|DefaultAccounts\.(Chart|IsGroup|IsDebitNature|SectionOf|EntityGroups|EnsureAsync)\b|string (cashBoxes|banks) = DefaultAccounts");
        var constant = new Regex(@"\bDefaultAccounts\.[A-Z]\w*\b");
        var offenders = Lines(SeedFiles)
            .Where(l => constant.IsMatch(l.Text) && !allowedUse.IsMatch(l.Text))
            // أدوار الإعدادات: الافتراضي يُحل بـ Role.Effective/SystemCode؛ وتعريف الدور سطر يبدأ بالثابت مع نوعه
            .Where(l => !(l.File == "PostingAccounts.cs" && Regex.IsMatch(l.Text, @"^\s*(new\(.*)?DefaultAccounts\.\w+, (Asset|Expense|Revenue|ProfitOrLoss|new\[\])")))
            // متابعة سطر EnsureAsync (وسائط الرموز الافتراضية كمفاتيح)
            .Where(l => !Regex.IsMatch(l.Text, @"^\s*DefaultAccounts\.\w+(, DefaultAccounts\.\w+)*\);\s*$"))
            // مفاتيح خريطة حسابات النظام المحلولة (FixedAssetService)
            .Where(l => !Regex.IsMatch(l.Text, @"ids\[DefaultAccounts\.\w+\]|var defaults = new\[\] \{ DefaultAccounts"))
            .Select(l => $"{l.File}:{l.Line}: {l.Text.Trim()}")
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Accounts_are_not_classified_by_numeric_code_prefixes()
    {
        var prefix = new Regex(@"\.(Code|AccountCode)\.StartsWith\(\s*""\d+""");
        var offenders = Lines().Where(l => prefix.IsMatch(l.Text)).Select(l => $"{l.File}:{l.Line}: {l.Text.Trim()}").ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public void Journal_line_code_snapshot_is_not_used_as_a_key_on_the_raw_table()
    {
        // سطر قيد من جدوله مباشرة ثم شرط أو تجميع على رمزه (لا LedgerLines.Current)
        var raw = new Regex(@"Set<JournalEntryLine>\(\)[^;]*(Where|Any|AnyAsync|GroupBy|Count)\([^;]*\bl\.AccountCode\b");
        var offenders = Lines("LedgerLines.cs").Where(l => raw.IsMatch(l.Text)).Select(l => $"{l.File}:{l.Line}: {l.Text.Trim()}").ToList();
        Assert.Empty(offenders);
    }
}
