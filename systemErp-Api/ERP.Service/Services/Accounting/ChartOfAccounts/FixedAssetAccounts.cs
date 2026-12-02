using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// حسابا فئة الأصل الثابت: كل حساب حركة تحت الأصول الثابتة (12/121، مثل «السيارات») له «مجمع إهلاك {الفئة}» تحت مجموعة «مجمع الإهلاك»
/// في الخصوم (<see cref="AccumulatedGroupKey"/>؛ حسابات 122 القديمة تبقى كما هي) و«إهلاك {الفئة}» تحت مصروف الإهلاك (523)، تشترك فيهما أصول الفئة كلها (<see cref="LinkedEntityType.FixedAssetAccount"/>،
/// و<c>LinkedEntityId</c> معرّف حساب الفئة، والدور من نوع الحساب).
/// والحساب الرئيسي تحت 121 (فئة رئيسية مثل «السيارات» بفروعها) له حسابان رئيسيان بالاسمين نفسيهما، فتنشأ شجرة موازية: حسابا كل فرع
/// تحت حسابي أبيه («مجمع إهلاك سيارة 1» تحت «مجمع إهلاك السيارات»)، والفئة المباشرة تحت 121 حساباها تحت 122/523.
/// <list type="bullet">
/// <item>يُنشآن مع حساب الفئة، وعند تعريف أصل عليها، وعند نقل حساب إليها، وبزر «إنشاء الناقص» للحسابات القائمة. لا يُنشأ إلا الناقص (بحث بالربط لا بالاسم)
/// بقفل على حساب الفئة داخل المعاملة، والفهرسان الفريدان المرشّحان على (المنشأة، الفئة) لكل دور ضمان أخير.</item>
/// <item>إن كان 122 أو 523 مستخدماً مباشرة (<see cref="IAccountService.CanHoldSubAccountsAsync"/>) لا يُنشأ تحته شيء، وتبقى الأصول عليه كما كانت.</item>
/// <item>اسماهما يتبعان اسم الفئة ولا يُعدَّلان منفردين، ويبقيان تحت مجموعتيهما عند أي نقل، ولا يُحذفان إلا مع الفئة بلا أثر محاسبي.</item>
/// <item>حسابات الأصول القديمة (<see cref="LinkedEntityType.FixedAsset"/> المخصصة لكل أصل، أو 122/523 مباشرة) لا تُمس.</item>
/// </list>
/// </summary>
public static class FixedAssetAccounts
{
    public enum Role { Accumulated, Expense }

    /// <summary>«الأصول الثابتة» (12) برمزها الحالي: فئات الأصول (سيارات، أثاث...) تُعرَّف تحتها مباشرة.</summary>
    public static string GroupCode(ErpDbContext db) => SystemAccounts.Code(db, DefaultAccounts.FixedAssetsRoot);

    /// <summary>
    /// «الأصول الثابتة المادية» (121) القديمة: لم تعد تُنشأ، وتبقى في المنشآت التي عليها بيانات. فروعها فئات كما كانت، وهي نفسها
    /// فئة فقط إن بقيت حساب حركة (منشأة سجّلت أصولها عليها مباشرة).
    /// </summary>
    public static string LegacyAssetsCode(ErpDbContext db) => SystemAccounts.Code(db, DefaultAccounts.FixedAssets);

    /// <summary>
    /// مجموعتا الإهلاك الجديدتان: «مجمع الإهلاك» تحت الخصوم (دائن) و«الإهلاكات» تحت المصروفات (مدين)، وتحت كل منهما حساب بالاسم
    /// نفسه لكل حساب تحت الأصول الثابتة. ليستا من الشجرة الافتراضية فلا يُحجز لهما رقم: تُنشآن عند أول حاجة بأول رمز حر تحت الخصوم/المصروفات
    /// وتُعرفان بهذا الربط (AccountBinding) لا برقمهما.
    /// </summary>
    public const string AccumulatedGroupKey = "FixedAssets.AccumulatedDepreciationGroup";
    public const string ExpenseGroupKey = "FixedAssets.DepreciationExpenseGroup";

    private static string GroupKeyOf(Role role) => role == Role.Accumulated ? AccumulatedGroupKey : ExpenseGroupKey;

    /// <summary>المجموعة القديمة للدور: مجمع الإهلاك (122) أو مصروف الإهلاك (523). تبقى بأرصدتها وحساباتها، ولا يُنشأ تحتها جديد بعد وجود المجموعة الجديدة.</summary>
    public static string LegacyCode(ErpDbContext db, Role role)
        => SystemAccounts.Code(db, role == Role.Accumulated ? DefaultAccounts.AccumulatedDepreciation : DefaultAccounts.DepreciationExpense);

    private static string? BoundGroupCode(ErpDbContext db, Role role)
    {
        var key = GroupKeyOf(role);
        return (from b in db.Set<AccountBinding>().AsNoTracking()
                join a in db.Set<Account>().AsNoTracking() on b.AccountId equals a.Id
                where b.SemanticKey == key
                select a.Code).FirstOrDefault();
    }

    /// <summary>أب حساب الدور الجديد: المجموعة الجديدة للدور (أو القديمة 122/523 قبل إنشائها)، برمزه الحالي.</summary>
    public static string ParentCode(ErpDbContext db, Role role) => BoundGroupCode(db, role) ?? LegacyCode(db, role);

    /// <summary>مجموعات الدور المقبولة: الجديدة والقديمة (لحساباتها القائمة).</summary>
    public static string[] RoleGroups(ErpDbContext db, Role role) => new[] { ParentCode(db, role), LegacyCode(db, role) }.Distinct().ToArray();

    /// <summary>
    /// ينشئ مجموعة الدور إن لم توجد (حساب نظام رئيسي) بأول رمز حر تحت الخصوم (2) أو المصروفات (5) لا يبدأ به رمز قائم
    /// (فلا تبدو 530 مثلاً فرعاً لها)، ويعيد رمزها. بقفل داخل المعاملة فلا تتكرر بين طلبين متزامنين.
    /// </summary>
    public static async Task<string> EnsureRoleGroupAsync(ErpDbContext db, Role role, CancellationToken ct)
    {
        if (BoundGroupCode(db, role) is { } code) return code;
        await HierarchicalCodes.LockAsync(db, "fixed_asset_group:" + role, ct);
        if (BoundGroupCode(db, role) is { } locked) return locked;

        var rootDefault = role == Role.Accumulated ? "2" : "5";
        await DefaultAccounts.EnsureAsync(db, ct, rootDefault);
        var rootCode = SystemAccounts.Code(db, rootDefault);
        var root = await db.Set<Account>().FirstAsync(a => a.Code == rootCode, ct);
        var codes = await db.Set<Account>().AsNoTracking().Where(a => a.Code.StartsWith(rootCode)).Select(a => a.Code).ToListAsync(ct);
        var newCode = Enumerable.Range(1, 9).Select(d => rootCode + d).FirstOrDefault(c => !codes.Any(x => x.StartsWith(c, StringComparison.Ordinal)))
            ?? throw new ConflictException(Messages.SubAccountCodesExhausted);
        var (nameAr, nameEn) = role == Role.Accumulated ? ("مجمع الإهلاك", "Accumulated Depreciation") : ("الإهلاكات", "Depreciation");
        var group = new Account
        {
            Code = newCode, NameAr = nameAr, NameEn = nameEn, Type = role == Role.Accumulated ? AccountCategory.Liability : AccountCategory.Expense,
            ParentCode = root.Code, Level = root.Level + 1, IsDebitNature = role == Role.Expense, IsSystem = true, IsGroup = true,
            Currency = root.Currency,
            // تصنيف القوائم: مجمع الإهلاك التزام غير متداول، والإهلاكات مصروف تشغيلي
            StatementSection = role == Role.Accumulated ? AccountStatementSection.NonCurrentLiability : AccountStatementSection.OperatingExpense,
        };
        root.IsGroup = true;
        db.Add(group);
        db.Add(new AccountBinding { SemanticKey = GroupKeyOf(role), AccountId = group.Id });
        await db.SaveChangesAsync(ct);
        return newCode;
    }

    public static bool IsLinked(Account a) => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount;

    public static Role RoleOf(Account a) => a.Type == AccountCategory.Expense ? Role.Expense : Role.Accumulated;

    /// <summary>أنواع حساب الدور المقبولة: مجمع الإهلاك خصوم (الجديد) أو أصول (القديم تحت 122)، ومصروف الإهلاك مصروف.</summary>
    private static bool TypeFits(Role role, AccountCategory type)
        => role == Role.Expense ? type == AccountCategory.Expense : type is AccountCategory.Liability or AccountCategory.Asset;

    private static bool WithinRoleGroups(ErpDbContext db, IReadOnlyDictionary<string, string?> parents, string? code, Role role)
        => RoleGroups(db, role).Any(g => IsWithin(parents, code, g));

    /// <summary>حسابا الفئة باسمها نفسه (تحت «مجمع الإهلاك» و«الإهلاكات»): الدور تعرفه المجموعة لا الاسم.</summary>
    public static (string Ar, string En) Names(Role role, string nameAr, string? nameEn)
    {
        var ar = nameAr.Trim();
        return (ar, string.IsNullOrWhiteSpace(nameEn) ? ar : nameEn.Trim());
    }

    public static IQueryable<Account> PairQuery(ErpDbContext db, Guid assetAccountId)
        => db.Set<Account>().Where(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount && a.LinkedEntityId == assetAccountId);

    /// <summary>خريطة الرمز ← رمز الأب كما هي محفوظة (سلسلة الآباء الفعلية لا بداية الرمز).</summary>
    public static async Task<Dictionary<string, string?>> ParentsAsync(ErpDbContext db, CancellationToken ct)
        => await db.Set<Account>().AsNoTracking().Select(a => new { a.Code, a.ParentCode }).ToDictionaryAsync(a => a.Code, a => a.ParentCode, ct);

    /// <summary>
    /// منطقة فئات الأصول: كل ما تحت «الأصول الثابتة» (12) مباشرة أو بفروعه (ومنه 121 القديمة وفروعها)، عدا مجمع الإهلاك القديم (122)
    /// وفروعه. <paramref name="code"/> رمز الحساب نفسه (قد لا يكون محفوظاً بعد)، و<paramref name="parentCode"/> أبوه.
    /// </summary>
    public static bool InCategoryArea(ErpDbContext db, IReadOnlyDictionary<string, string?> parents, string? code, string? parentCode)
    {
        var accumulated = LegacyCode(db, Role.Accumulated);
        if (code == accumulated) return false;
        return IsWithin(parents, parentCode, GroupCode(db)) && !IsWithin(parents, parentCode, accumulated);
    }

    /// <summary>هل <paramref name="code"/> هو <paramref name="group"/> أو أحد فروعه؟</summary>
    public static bool IsWithin(IReadOnlyDictionary<string, string?> parents, string? code, string group)
    {
        var seen = new HashSet<string>();
        for (var c = code; c != null && seen.Add(c); c = parents.GetValueOrDefault(c))
            if (c == group) return true;
        return false;
    }

    /// <summary>
    /// نوع حساب الفئة: <see cref="Kind.Posting"/> حساب حركة تُسجَّل عليه الأصول، و<see cref="Kind.Group"/> فئة رئيسية (مثل «السيارات» بفروعها)
    /// لها حسابا إهلاك رئيسيان تتجمع تحتهما حسابات فروعها.
    /// </summary>
    public enum Kind { Posting, Group }

    /// <summary>
    /// نوع حساب فئة الأصل الثابت، أو null إن لم يكن فئة: من نوع الأصول، غير مرتبط بكيان، تحت الأصول الثابتة المادية.
    /// حساب الحركة بلا أبناء فئة (وكذلك 121 نفسها إن بقيت حساب حركة كما في المنشآت القديمة)، والرئيسي تحتها فئة رئيسية (121 نفسها ليست فئة).
    /// </summary>
    public static async Task<Kind?> KindAsync(ErpDbContext db, Account a, CancellationToken ct)
    {
        if (a.Type != AccountCategory.Asset || a.LinkedEntityType is not (null or LinkedEntityType.General)) return null;
        // حسابات النظام ليست فئات، إلا 121 القديمة حين بقيت حساب حركة عليه أصول
        var legacy = LegacyAssetsCode(db);
        if (a.IsSystem && a.Code != legacy) return null;
        if (!InCategoryArea(db, await ParentsAsync(db, ct), a.Code, a.ParentCode)) return null;
        if (a.IsGroup || await db.Set<Account>().AnyAsync(c => c.ParentCode == a.Code && c.Id != a.Id, ct))
            return a.Code == legacy ? null : Kind.Group;
        return Kind.Posting;
    }

    /// <summary>
    /// حساب فئة أصل ثابت تُسجَّل عليه الأصول: حساب حركة بلا أبناء، غير مرتبط بكيان، تحت الأصول الثابتة المادية
    /// (أو هي نفسها إن بقيت حساب حركة كما في المنشآت التي سجلت أصولها عليها مباشرة).
    /// </summary>
    public static async Task<bool> IsAssetAccountAsync(ErpDbContext db, Account a, CancellationToken ct)
        => await KindAsync(db, a, ct) == Kind.Posting;

    /// <summary>
    /// طبيعة الحساب الجديد في مجموعات الأصول الثابتة: تحت مجمع الإهلاك دائنة، وتحت الأصول الثابتة المادية ومصروف الإهلاك مدينة؛
    /// null خارجها (تبقى كما أُرسلت).
    /// </summary>
    public static bool? NatureUnder(ErpDbContext db, IReadOnlyDictionary<string, string?> parents, string? parentCode)
    {
        if (WithinRoleGroups(db, parents, parentCode, Role.Accumulated)) return false;
        if (InCategoryArea(db, parents, null, parentCode) || WithinRoleGroups(db, parents, parentCode, Role.Expense)) return true;
        return null;
    }

    /// <summary>
    /// حسابا الفئة (شجرة موازية): الموجود كما هو (ويتبع الفئة رئيسياً أو فرعياً)، والناقص يُنشأ تحت حساب الدور المقابل لأب الفئة
    /// («مجمع إهلاك السيارات» لفروع «السيارات»، و122/523 لفئة مباشرة تحت 121) إن كان يقبل حسابات فرعية (وإلا null فيبقى الأصل على الحساب العام).
    /// حساب لا يصلح فئة يعيد (null, null).
    /// </summary>
    public static async Task<(Guid? Accumulated, Guid? Expense)> EnsureAsync(ErpDbContext db, IAccountService accounts, Account asset, CancellationToken ct)
    {
        if (await KindAsync(db, asset, ct) is not { } kind) return (null, null);
        await HierarchicalCodes.LockAsync(db, $"fixed_asset_accounts:{asset.Id:N}", ct);
        var pair = await PairQuery(db, asset.Id).ToListAsync(ct);
        await MatchKindAsync(db, asset, pair, kind, ct);
        var accumulated = pair.FirstOrDefault(a => RoleOf(a) == Role.Accumulated)?.Id ?? await CreateAsync(db, accounts, asset, kind, Role.Accumulated, ct);
        var expense = pair.FirstOrDefault(a => RoleOf(a) == Role.Expense)?.Id ?? await CreateAsync(db, accounts, asset, kind, Role.Expense, ct);
        return (accumulated, expense);
    }

    /// <summary>
    /// حسابا الفئة يتبعانها رئيسياً أو فرعياً (تحويل الفئة بعد إنشائهما): إلى رئيسي بلا قيود ولا أصول عليهما، وإلى حركة بلا فروع تحتهما؛ وإلا 409.
    /// </summary>
    private static async Task MatchKindAsync(ErpDbContext db, Account asset, List<Account> pair, Kind kind, CancellationToken ct)
    {
        var isGroup = kind == Kind.Group;
        var changed = false;
        foreach (var a in pair.Where(a => a.IsGroup != isGroup))
        {
            var blocked = isGroup
                ? await db.Set<JournalEntryLine>().AnyAsync(l => l.AccountId == a.Id, ct)
                    || await db.Set<FixedAsset>().AnyAsync(f => f.AccumulatedDepreciationAccountId == a.Id || f.DepreciationExpenseAccountId == a.Id, ct)
                : await db.Set<Account>().AnyAsync(c => c.ParentCode == a.Code, ct);
            if (blocked) throw new ConflictException(string.Format(Messages.FixedAssetCategoryHasHistory, asset.Code));
            a.IsGroup = isGroup;
            changed = true;
        }
        if (changed) await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// أب حساب الدور الجديد: حساب الدور الرئيسي لأب الفئة إن كان أبوها فئة رئيسية تحت 121 (يُنشأ إن نقص)، وإلا 122/523.
    /// </summary>
    private static async Task<string> MirrorParentAsync(ErpDbContext db, IAccountService accounts, Account asset, Role role, CancellationToken ct)
    {
        var root = ParentCode(db, role);
        if (string.IsNullOrEmpty(asset.ParentCode) || asset.ParentCode == GroupCode(db)) return root;
        var parent = await db.Set<Account>().FirstOrDefaultAsync(a => a.Code == asset.ParentCode, ct);
        if (parent == null || await KindAsync(db, parent, ct) != Kind.Group) return root;
        var (accumulated, expense) = await EnsureAsync(db, accounts, parent, ct);
        var mirrorId = role == Role.Accumulated ? accumulated : expense;
        var mirror = mirrorId == null ? null : await db.Set<Account>().AsNoTracking().FirstOrDefaultAsync(a => a.Id == mirrorId, ct);
        return mirror is { IsGroup: true } ? mirror.Code : root;
    }

    private static async Task<Guid?> CreateAsync(ErpDbContext db, IAccountService accounts, Account asset, Kind kind, Role role, CancellationToken ct)
    {
        // حساب الدور تحت مجموعته الجديدة: «مجمع الإهلاك» في الخصوم أو «الإهلاكات» في المصروفات (تُنشأ إن نقصت)
        await EnsureRoleGroupAsync(db, role, ct);
        var parentCode = await MirrorParentAsync(db, accounts, asset, role, ct);
        if (!await accounts.CanHoldSubAccountsAsync(parentCode, ct)) return null;
        var (nameAr, nameEn) = Names(role, asset.NameAr, asset.NameEn);
        var id = (await accounts.CreateLinkedChildAccountAsync(parentCode, LinkedEntityType.FixedAssetAccount, asset.Id, nameAr, nameEn, ct)).Id;
        // فئة رئيسية: حساباها رئيسيان تتجمع تحتهما حسابات فروعها
        if (kind == Kind.Group) (await db.Set<Account>().FirstAsync(a => a.Id == id, ct)).IsGroup = true;
        // الأب صار رئيسياً بفروعه (كمجموعات الكيانات)
        var parent = await db.Set<Account>().FirstAsync(a => a.Code == parentCode, ct);
        parent.IsGroup = true;
        await db.SaveChangesAsync(ct);
        return id;
    }

    /// <summary>اسما حسابي الفئة يتبعان اسمها (الرمز لا يتغير).</summary>
    public static async Task RenameAsync(ErpDbContext db, Account asset, CancellationToken ct)
    {
        foreach (var a in await PairQuery(db, asset.Id).ToListAsync(ct))
            (a.NameAr, a.NameEn) = Names(RoleOf(a), asset.NameAr, asset.NameEn);
    }

    /// <summary>
    /// حسابا الفئة إن كان يجوز حذفهما معها (أو مع تحويلها إلى رئيسي): لا قيود عليهما ولا أصول تستخدمهما ولا فروع لهما، وإلا 409.
    /// </summary>
    public static async Task<List<Account>> DroppablePairAsync(ErpDbContext db, Account asset, CancellationToken ct)
    {
        var pair = await PairQuery(db, asset.Id).ToListAsync(ct);
        if (pair.Count == 0) return pair;
        var ids = pair.Select(a => a.Id).ToList();
        var codes = pair.Select(a => a.Code).ToList();
        if (await db.Set<JournalEntryLine>().AnyAsync(l => l.AccountId != null && ids.Contains(l.AccountId.Value), ct)
            || await db.Set<FixedAsset>().AnyAsync(f => ids.Contains(f.AccumulatedDepreciationAccountId)
                || (f.DepreciationExpenseAccountId != null && ids.Contains(f.DepreciationExpenseAccountId.Value)), ct)
            || await db.Set<Account>().AnyAsync(a => a.ParentCode != null && codes.Contains(a.ParentCode), ct))
            throw new ConflictException(string.Format(Messages.FixedAssetCategoryHasHistory, asset.Code));
        return pair;
    }

    /// <summary>
    /// تغيير أب حساب (نافذة التعديل): حساب الإهلاك المرتبط يبقى تحت مجموعة دوره، وحساب تحت الأصول الثابتة المادية لا يخرج منها.
    /// </summary>
    public static async Task EnsureParentAllowedAsync(ErpDbContext db, Account existing, string? newParentCode, CancellationToken ct)
    {
        var parents = await ParentsAsync(db, ct);
        if (IsLinked(existing) && !WithinRoleGroups(db, parents, newParentCode, RoleOf(existing)))
            throw new ValidationFailedException(string.Format(Messages.FixedAssetPairMustStayInGroup, ParentCode(db, RoleOf(existing))));
        var assets = GroupCode(db);
        if (!existing.IsSystem && InCategoryArea(db, parents, existing.Code, existing.ParentCode) && !IsWithin(parents, newParentCode, assets))
            throw new ValidationFailedException(string.Format(Messages.FixedAssetAccountMustStayInGroup, assets));
    }

    /// <summary>ما يمنع نقل الحساب (وأبنائه) إلى <paramref name="newParent"/> من قواعد الأصول الثابتة.</summary>
    public static List<string> MoveProblems(ErpDbContext db, IReadOnlyCollection<Account> chart, Account root, Account newParent, IEnumerable<Account> subtree)
    {
        var parents = chart.GroupBy(a => a.Code).ToDictionary(g => g.Key, g => g.First().ParentCode);
        var problems = new List<string>();
        var assets = GroupCode(db);
        if (!root.IsSystem && InCategoryArea(db, parents, root.Code, root.ParentCode) && !IsWithin(parents, newParent.Code, assets))
            problems.Add(string.Format(Messages.FixedAssetAccountMustStayInGroup, assets));
        foreach (var role in subtree.Where(IsLinked).Select(RoleOf).Distinct())
            if (!WithinRoleGroups(db, parents, newParent.Code, role))
                problems.Add(string.Format(Messages.FixedAssetPairMustStayInGroup, ParentCode(db, role)));
        return problems;
    }

    /// <summary>فحص بلا كتابة: حسابات الفئات وحالة حسابي كل منها، والحسابات القابلة للربط اليدوي.</summary>
    public static async Task<FixedAssetAccountsReportDto> ReportAsync(ErpDbContext db, IAccountService accounts, CancellationToken ct)
    {
        var chart = await db.Set<Account>().AsNoTracking().ToListAsync(ct);
        var parents = chart.GroupBy(a => a.Code).ToDictionary(g => g.Key, g => g.First().ParentCode);
        var withChildren = chart.Where(a => a.ParentCode != null).Select(a => a.ParentCode!).ToHashSet();
        var group = GroupCode(db);
        var accumulatedParent = ParentCode(db, Role.Accumulated);
        var expenseParent = ParentCode(db, Role.Expense);
        bool Posting(Account a) => !a.IsGroup && !withChildren.Contains(a.Code) && a.LinkedEntityType is null or LinkedEntityType.General;

        var pairs = chart.Where(IsLinked).ToLookup(a => a.LinkedEntityId);
        var assetCounts = await db.Set<FixedAsset>().AsNoTracking().GroupBy(f => f.AssetAccountId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(g => g.Key, g => g.Count, ct);
        static FixedAssetAccountRefDto? Ref(Account? a) => a == null ? null : new FixedAssetAccountRefDto { Id = a.Id, Code = a.Code, NameAr = a.NameAr };

        var report = new FixedAssetAccountsReportDto
        {
            AccumulatedParentCode = accumulatedParent,
            ExpenseParentCode = expenseParent,
            // مجموعة الخصوم تُنشأ عند أول حاجة: قبل وجودها متاحة دائماً
            AccumulatedParentAvailable = BoundGroupCode(db, Role.Accumulated) == null || await accounts.CanHoldSubAccountsAsync(accumulatedParent, ct),
            ExpenseParentAvailable = BoundGroupCode(db, Role.Expense) == null || await accounts.CanHoldSubAccountsAsync(expenseParent, ct),
        };
        report.Accounts = chart
            .Where(a => a.Type == AccountCategory.Asset && Posting(a) && (!a.IsSystem || a.Code == LegacyAssetsCode(db)) && InCategoryArea(db, parents, a.Code, a.ParentCode))
            .OrderBy(a => a.Code.Length).ThenBy(a => a.Code, StringComparer.Ordinal)
            .Select(a => new FixedAssetAccountStatusDto
            {
                AssetAccountId = a.Id, Code = a.Code, NameAr = a.NameAr,
                Accumulated = Ref(pairs[a.Id].FirstOrDefault(p => RoleOf(p) == Role.Accumulated)),
                Expense = Ref(pairs[a.Id].FirstOrDefault(p => RoleOf(p) == Role.Expense)),
                AssetCount = assetCounts.GetValueOrDefault(a.Id),
            }).ToList();
        report.MissingCount = report.Accounts.Sum(s => (s.Accumulated == null ? 1 : 0) + (s.Expense == null ? 1 : 0));
        report.Candidates = chart
            .Where(a => Posting(a) && !a.IsSystem)
            .Select(a => (Account: a, Role: (Role?)(TypeFits(Role.Accumulated, a.Type) && !a.IsDebitNature && WithinRoleGroups(db, parents, a.ParentCode, Role.Accumulated) ? Role.Accumulated
                : a.Type == AccountCategory.Expense && a.IsDebitNature && WithinRoleGroups(db, parents, a.ParentCode, Role.Expense) ? Role.Expense : null)))
            .Where(x => x.Role != null)
            .OrderBy(x => x.Account.Code.Length).ThenBy(x => x.Account.Code, StringComparer.Ordinal)
            .Select(x => new FixedAssetAccountCandidateDto
            {
                Id = x.Account.Id, Code = x.Account.Code, NameAr = x.Account.NameAr, Role = x.Role == Role.Accumulated ? "accumulated" : "expense",
            }).ToList();
        return report;
    }

    /// <summary>ينشئ الناقص لكل حسابات الفئات القائمة (لا يمس الموجود ولا الأرصدة ولا القيود). داخل معاملة المستدعي.</summary>
    public static async Task<FixedAssetAccountsReportDto> EnsureAllAsync(ErpDbContext db, IAccountService accounts, CancellationToken ct)
    {
        await DefaultAccounts.EnsureAsync(db, ct, DefaultAccounts.FixedAssetsRoot);
        var linkedBefore = await db.Set<Account>().CountAsync(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount, ct);
        // الفئات الرئيسية أولاً من الأعلى، فتنشأ حسابات فروعها تحت حساباتها
        var parents = await ParentsAsync(db, ct);
        var group = GroupCode(db);
        var withChildren = parents.Values.Where(p => p != null).Select(p => p!).ToHashSet();
        var groups = (await db.Set<Account>().Where(a => a.Type == AccountCategory.Asset && a.Code != group && !a.IsSystem
                && (a.LinkedEntityType == null || a.LinkedEntityType == LinkedEntityType.General)).ToListAsync(ct))
            .Where(a => (a.IsGroup || withChildren.Contains(a.Code)) && InCategoryArea(db, parents, a.Code, a.ParentCode))
            .OrderBy(a => a.Level).ThenBy(a => a.Code.Length).ThenBy(a => a.Code, StringComparer.Ordinal);
        foreach (var category in groups) await EnsureAsync(db, accounts, category, ct);

        var before = await ReportAsync(db, accounts, ct);
        foreach (var status in before.Accounts.Where(s => s.Accumulated == null || s.Expense == null))
        {
            var asset = await db.Set<Account>().FirstAsync(a => a.Id == status.AssetAccountId, ct);
            await EnsureAsync(db, accounts, asset, ct);
        }
        var after = await ReportAsync(db, accounts, ct);
        after.CreatedCount = await db.Set<Account>().CountAsync(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount, ct) - linkedBefore;
        return after;
    }

    /// <summary>
    /// يربط حساباً قائماً تحت مجمع الإهلاك و/أو مصروف الإهلاك بحساب فئة: حساب حركة تحت مجموعة دوره وبتصنيفه وطبيعته، غير مرتبط بكيان
    /// أو بفئة أخرى، ولا تستخدمه أصول من فئة أخرى؛ والفئة بلا حساب لهذا الدور. اسمه يتبع اسم الفئة. داخل معاملة المستدعي.
    /// </summary>
    public static async Task<FixedAssetAccountsReportDto> LinkAsync(ErpDbContext db, IAccountService accounts, LinkFixedAssetAccountsRequest request, CancellationToken ct)
    {
        if (request.AccumulatedAccountId is null && request.ExpenseAccountId is null)
            throw new ValidationFailedException(Messages.FixedAssetLinkNothingSelected);
        var asset = await db.Set<Account>().FirstOrDefaultAsync(a => a.Id == request.AssetAccountId, ct)
            ?? throw new NotFoundException(Messages.AccountNotFound);
        if (!await IsAssetAccountAsync(db, asset, ct))
            throw new ValidationFailedException(string.Format(Messages.FixedAssetCategoryAccountInvalid, asset.Code));

        await HierarchicalCodes.LockAsync(db, $"fixed_asset_accounts:{asset.Id:N}", ct);
        var pair = await PairQuery(db, asset.Id).ToListAsync(ct);
        var parents = await ParentsAsync(db, ct);
        foreach (var (id, role) in new[] { (request.AccumulatedAccountId, Role.Accumulated), (request.ExpenseAccountId, Role.Expense) })
        {
            if (id is not Guid accountId) continue;
            var current = pair.FirstOrDefault(a => RoleOf(a) == role);
            if (current?.Id == accountId) continue;
            if (current != null) throw new ConflictException(string.Format(Messages.FixedAssetCategoryAlreadyLinked, asset.Code, current.Code));

            var target = await db.Set<Account>().FirstOrDefaultAsync(a => a.Id == accountId, ct) ?? throw new NotFoundException(Messages.AccountNotFound);
            var group = ParentCode(db, role);
            if (target.IsSystem || !WithinRoleGroups(db, parents, target.ParentCode, role))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetLinkOutsideGroup, target.Code, group));
            if (!TypeFits(role, target.Type) || target.IsDebitNature != (role == Role.Expense))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetLinkWrongClassification, target.Code));
            if (target.IsGroup || await db.Set<Account>().AnyAsync(a => a.ParentCode == target.Code, ct))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetLinkMustBePosting, target.Code));
            if (target.LinkedEntityType is not (null or LinkedEntityType.General))
                throw new ConflictException(string.Format(Messages.FixedAssetLinkAlreadyLinked, target.Code));
            if (await db.Set<FixedAsset>().AnyAsync(f => f.AssetAccountId != asset.Id
                    && (f.AccumulatedDepreciationAccountId == target.Id || f.DepreciationExpenseAccountId == target.Id), ct))
                throw new ConflictException(string.Format(Messages.FixedAssetLinkUsedByOtherAsset, target.Code));

            target.LinkedEntityType = LinkedEntityType.FixedAssetAccount;
            target.LinkedEntityId = asset.Id;
            (target.NameAr, target.NameEn) = Names(role, asset.NameAr, asset.NameEn);
            pair.Add(target);
        }
        await db.SaveChangesAsync(ct);
        return await ReportAsync(db, accounts, ct);
    }
}
