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
        var allowedUse = new Regex(@"SystemAccounts\.(Code|CodeAsync|CodesAsync|KeyOf|Ref|RefAsync)\(|SystemCode\(|SystemRef\(|RoleRef\(|System\(DefaultAccounts|EnsureAsync\(|DefaultAccounts\.(Chart|IsGroup|IsDebitNature|SectionOf|EntityGroups|EnsureAsync)\b|string (cashBoxes|banks) = DefaultAccounts");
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

    // ---------- بناء أسطر القيد بالمعرّف (المرحلة 4ب) ----------

    /// <summary>
    /// المحرك نفسه (يحل الرمز للمدخل اليدوي والسطر القديم بلا معرّف) والقيد اليدوي (عقد API يقبل الرمز للتوافق ويمرّر المعرّف معه) خارج القاعدة.
    /// </summary>
    private static readonly string[] PostingBoundaryFiles = { "AccountingPostingService.cs", "JournalService.cs", "PostingDiagnostics.cs" };

    /// <summary>سطر يبني سطر قيد: المُنشئ الصريح، أو <c>PostingLine.For</c>، أو <c>new(</c> داخل قائمة أسطر قيد أو إضافة إليها.</summary>
    private static readonly Regex PostingLineConstruction = new(
        @"new PostingLine\(|PostingLine\.For\(|List<PostingLine>\s*\{\s*new\(|\b(lines|debits|extra|posting|costLines|postingLines)\.(Add|Insert)\((0,\s*)?new\(|\?\s*new\(|:\s*new\(");

    private static IEnumerable<(string File, int Line, string Text)> PostingLineConstructions()
        => Lines(PostingBoundaryFiles).Where(l => PostingLineConstruction.IsMatch(l.Text) && (l.Text.Contains("PostingLine") || PostingFile(l.File)));

    private static readonly HashSet<string> FilesBuildingPostingLines = Directory.Exists(ServiceRoot())
        ? Directory.EnumerateFiles(ServiceRoot(), "*.cs", SearchOption.AllDirectories)
            .Where(f => File.ReadAllText(f).Contains("PostingLine")).Select(Path.GetFileName).OfType<string>().ToHashSet()
        : new();

    private static bool PostingFile(string file) => FilesBuildingPostingLines.Contains(file);

    /// <summary>
    /// حقل رمز مسجَّل له معرّف (الكيان، الإعداد، المستند، الطرف، الموقع...) لا يُمرَّر لسطر قيد وحده: المرجع من الحقلين معاً
    /// (<c>AccountRef.Of(x.Code, x.Id)</c> أو <c>new AccountRef(...)</c> أو مُنشئ يمرّر المعرّف)، فلا يُحل الحساب بالرمز والمعرّف متوفر.
    /// </summary>
    [Fact]
    public void Posting_lines_do_not_take_a_registered_code_field_without_its_account_id()
    {
        var pairs = ERP.Service.Data.AccountReferences.All
            .GroupBy(r => r.CodeProperty).ToDictionary(g => g.Key, g => g.Select(r => r.IdProperty).Distinct().ToList());
        // أول وسيط في مُنشئ سطر القيد: تعبير ينتهي بحقل رمز (x.InventoryAccountCode، s.VehicleExpenseAccount، dto.AccountCode!.Trim())
        var firstArg = new Regex(@"(?:new PostingLine|PostingLine\.For|new)\(\s*(?:[^,()]*\?\s*)?(?<owner>[\w\]\)!]+(?:\.\w+)*)\.(?<prop>\w+)!?(?:\.Trim\(\))?\s*(?:\?\?[^,]*)?,");
        var offenders = new List<string>();
        foreach (var l in PostingLineConstructions())
            foreach (Match m in firstArg.Matches(l.Text))
            {
                var prop = m.Groups["prop"].Value;
                if (!pairs.TryGetValue(prop, out var ids)) continue;
                if (ids.Any(id => l.Text.Contains("." + id) || l.Text.Contains(id + ")"))) continue; // المعرّف يُمرَّر في السطر نفسه
                offenders.Add($"{l.File}:{l.Line}: {l.Text.Trim()}");
            }
        Assert.Empty(offenders);
    }

    /// <summary>
    /// مصادر الحساب ذات الرمز وحده لا تبني سطر قيد: لكل منها نظير بالمعرّف (<c>InventoryRefAsync</c>، <c>ContractAccountRef</c>، <c>SiteRefsAsync</c>،
    /// <c>VarianceRefsAsync</c>، <c>SystemAccounts.Ref</c>، <c>TreasuryResolver.ResolveRef</c>، <c>PaymentMethodRules.AccountRefForAsync</c>،
    /// <c>XRef()</c> للإعدادات وحسابات المعرض). الرمز من هذه المصادر للعرض والتحقق فقط.
    /// </summary>
    [Fact]
    public void Posting_lines_are_not_built_from_code_only_account_sources()
    {
        var codeOnlySource = new Regex(
            @"\.InventoryAsync\(|\.ContractAccount\(|PostingAccounts\.SiteAsync\(|\.VarianceAsync\(|SystemAccounts\.(Code|CodeAsync|CodesAsync)\(|\.SystemCode\(|TreasuryResolver\.Resolve\(|PaymentMethodRules\.AccountForAsync\(|PosCashDrawer\.CashAccountAsync\(" +
            @"|\b(settings|accounts|s)\.(Inventory|Cogs|InventoryShortage|InventorySurplus|SalesRevenue|Purchases|PurchaseReturns|OpeningInventory|EndingInventory|OutputVat|InputVat|OutputExcise)\(");
        var offenders = PostingLineConstructions().Where(l => codeOnlySource.IsMatch(l.Text))
            .Select(l => $"{l.File}:{l.Line}: {l.Text.Trim()}").ToList();
        Assert.Empty(offenders);
    }

    /// <summary>حسابات إعدادات المعرض في سطر قيد بمرجعها (<c>VehicleInventoryAccountRef()</c>) لا بحقل الرمز وحده.</summary>
    [Fact]
    public void Showroom_settings_accounts_are_posted_by_reference()
    {
        var showroom = ERP.Service.Data.AccountReferences.All.Where(r => r.Entity.Name == "CarShowroomSettings").Select(r => r.CodeProperty).ToList();
        Assert.NotEmpty(showroom);
        var bare = new Regex(@"\b\w+\.(" + string.Join("|", showroom) + @")\b(?!Id|Ref)\s*[,)]");
        var offenders = PostingLineConstructions().Where(l => bare.IsMatch(l.Text)).Select(l => $"{l.File}:{l.Line}: {l.Text.Trim()}").ToList();
        Assert.Empty(offenders);
    }

    /// <summary>مرجع الحساب يحمل المعرّف للمحرك كما أُعطي، ومع الرمز النصي يبقى المُنشئ الأساسي (المسار القديم كما هو).</summary>
    [Fact]
    public void Account_reference_carries_the_id_into_the_posting_line()
    {
        var id = Guid.NewGuid();
        var byRef = new ERP.Core.DTOs.Accounting.PostingLine(new ERP.Core.DTOs.Accounting.AccountRef("1111", id), 10, 0, "n", null);
        Assert.Equal(id, byRef.AccountId);
        Assert.Equal("1111", byRef.AccountCode);
        var byCode = new ERP.Core.DTOs.Accounting.PostingLine("1111", 10, 0);
        Assert.Null(byCode.AccountId);
        Assert.Null(ERP.Core.DTOs.Accounting.AccountRef.Of(null, null));
        Assert.True(new ERP.Core.DTOs.Accounting.AccountRef("1111", id).SameAs(new("9999", id)));
        Assert.False(new ERP.Core.DTOs.Accounting.AccountRef("1111", id).SameAs(new("1111", Guid.NewGuid())));
    }
}
