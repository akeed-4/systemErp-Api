using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// حسابا فئة الأصل الثابت: كل حساب حركة تحت الأصول الثابتة المادية (121، مثل «السيارات») له «مجمع إهلاك {الفئة}» تحت مجمع الإهلاك (122)
/// و«إهلاك {الفئة}» تحت مصروف الإهلاك (523)، تشترك فيهما أصول الفئة كلها (<see cref="LinkedEntityType.FixedAssetAccount"/>،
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

    /// <summary>الأصول الثابتة المادية (121) برمزها الحالي.</summary>
    public static string GroupCode(ErpDbContext db) => SystemAccounts.Code(db, DefaultAccounts.FixedAssets);

    /// <summary>أب حساب الدور: مجمع الإهلاك (122) أو مصروف الإهلاك (523) برمزه الحالي.</summary>
    public static string ParentCode(ErpDbContext db, Role role)
        => SystemAccounts.Code(db, role == Role.Accumulated ? DefaultAccounts.AccumulatedDepreciation : DefaultAccounts.DepreciationExpense);

    public static bool IsLinked(Account a) => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount;

    public static Role RoleOf(Account a) => a.Type == AccountCategory.Expense ? Role.Expense : Role.Accumulated;

    private static AccountCategory TypeOf(Role role) => role == Role.Expense ? AccountCategory.Expense : AccountCategory.Asset;

    public static (string Ar, string En) Names(Role role, string nameAr, string? nameEn)
    {
        var ar = nameAr.Trim();
        var en = string.IsNullOrWhiteSpace(nameEn) ? ar : nameEn.Trim();
        return role == Role.Accumulated ? ($"مجمع إهلاك {ar}", $"Accumulated Depreciation - {en}") : ($"إهلاك {ar}", $"Depreciation - {en}");
    }

    public static IQueryable<Account> PairQuery(ErpDbContext db, Guid assetAccountId)
        => db.Set<Account>().Where(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount && a.LinkedEntityId == assetAccountId);

    /// <summary>خريطة الرمز ← رمز الأب كما هي محفوظة (سلسلة الآباء الفعلية لا بداية الرمز).</summary>
    public static async Task<Dictionary<string, string?>> ParentsAsync(ErpDbContext db, CancellationToken ct)
        => await db.Set<Account>().AsNoTracking().Select(a => new { a.Code, a.ParentCode }).ToDictionaryAsync(a => a.Code, a => a.ParentCode, ct);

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
        var group = GroupCode(db);
        if (a.Code != group && !IsWithin(await ParentsAsync(db, ct), a.ParentCode, group)) return null;
        if (a.IsGroup || await db.Set<Account>().AnyAsync(c => c.ParentCode == a.Code && c.Id != a.Id, ct))
            return a.Code == group ? null : Kind.Group;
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
        if (IsWithin(parents, parentCode, ParentCode(db, Role.Accumulated))) return false;
        if (IsWithin(parents, parentCode, GroupCode(db)) || IsWithin(parents, parentCode, ParentCode(db, Role.Expense))) return true;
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
        await DefaultAccounts.EnsureAsync(db, ct, DefaultAccounts.AccumulatedDepreciation, DefaultAccounts.DepreciationExpense);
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
        if (IsLinked(existing))
        {
            var group = ParentCode(db, RoleOf(existing));
            if (!IsWithin(parents, newParentCode, group)) throw new ValidationFailedException(string.Format(Messages.FixedAssetPairMustStayInGroup, group));
        }
        var assets = GroupCode(db);
        if (existing.Code != assets && IsWithin(parents, existing.ParentCode, assets) && !IsWithin(parents, newParentCode, assets))
            throw new ValidationFailedException(string.Format(Messages.FixedAssetAccountMustStayInGroup, assets));
    }

    /// <summary>ما يمنع نقل الحساب (وأبنائه) إلى <paramref name="newParent"/> من قواعد الأصول الثابتة.</summary>
    public static List<string> MoveProblems(ErpDbContext db, IReadOnlyCollection<Account> chart, Account root, Account newParent, IEnumerable<Account> subtree)
    {
        var parents = chart.GroupBy(a => a.Code).ToDictionary(g => g.Key, g => g.First().ParentCode);
        var problems = new List<string>();
        var assets = GroupCode(db);
        if (root.Code != assets && IsWithin(parents, root.ParentCode, assets) && !IsWithin(parents, newParent.Code, assets))
            problems.Add(string.Format(Messages.FixedAssetAccountMustStayInGroup, assets));
        foreach (var role in subtree.Where(IsLinked).Select(RoleOf).Distinct())
        {
            var group = ParentCode(db, role);
            if (!IsWithin(parents, newParent.Code, group)) problems.Add(string.Format(Messages.FixedAssetPairMustStayInGroup, group));
        }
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
            AccumulatedParentAvailable = await accounts.CanHoldSubAccountsAsync(accumulatedParent, ct),
            ExpenseParentAvailable = await accounts.CanHoldSubAccountsAsync(expenseParent, ct),
        };
        report.Accounts = chart
            .Where(a => a.Type == AccountCategory.Asset && Posting(a) && (a.Code == group || IsWithin(parents, a.ParentCode, group)))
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
            .Select(a => (Account: a, Role: (Role?)(a.Type == AccountCategory.Asset && !a.IsDebitNature && a.Code != accumulatedParent && IsWithin(parents, a.ParentCode, accumulatedParent) ? Role.Accumulated
                : a.Type == AccountCategory.Expense && a.IsDebitNature && a.Code != expenseParent && IsWithin(parents, a.ParentCode, expenseParent) ? Role.Expense : null)))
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
        await DefaultAccounts.EnsureAsync(db, ct, DefaultAccounts.FixedAssets, DefaultAccounts.AccumulatedDepreciation, DefaultAccounts.DepreciationExpense);
        var linkedBefore = await db.Set<Account>().CountAsync(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount, ct);
        // الفئات الرئيسية أولاً من الأعلى، فتنشأ حسابات فروعها تحت حساباتها
        var parents = await ParentsAsync(db, ct);
        var group = GroupCode(db);
        var withChildren = parents.Values.Where(p => p != null).Select(p => p!).ToHashSet();
        var groups = (await db.Set<Account>().Where(a => a.Type == AccountCategory.Asset && a.Code != group
                && (a.LinkedEntityType == null || a.LinkedEntityType == LinkedEntityType.General)).ToListAsync(ct))
            .Where(a => (a.IsGroup || withChildren.Contains(a.Code)) && IsWithin(parents, a.ParentCode, group))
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
            if (target.IsSystem || target.Code == group || !IsWithin(parents, target.ParentCode, group))
                throw new ValidationFailedException(string.Format(Messages.FixedAssetLinkOutsideGroup, target.Code, group));
            if (target.Type != TypeOf(role) || target.IsDebitNature != (role == Role.Expense))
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
