using System.Text.Json;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// نقل حساب إلى أب جديد وإعادة ترقيمه هو وأبنائه (docs/accountid-migration، المرحلة 8).
/// <list type="bullet">
/// <item>يُرفض قبل اجتياز فحص سلامة مراجع الحسابات، وتحت نفسه أو أبنائه، وتحت أب غير رئيسي أو من نوع آخر، وبرمز مستخدم خارج المنقولين.</item>
/// <item>الرمز الجديد للحساب: المطلوب (يبدأ برمز الأب الجديد) أو التالي تحت الأب الجديد؛ والأبناء يستبدلون بادئة الرمز القديم بالجديد.</item>
/// <item>حسابات النظام تُربط بمعرّفها قبل النقل؛ ومراجع الربط (الإعدادات، العملاء، الموردون، المواقع، المستندات...) تتبع بالمعرّف
/// عبر اتساق الحفظ، وسطور القيود تحتفظ بلقطة رمزها التاريخي، والأرصدة والمبالغ والتواريخ لا تُمس.</item>
/// </list>
/// </summary>
public class AccountMoveService : IAccountMoveService
{
    private const string TempPrefix = "~mv";
    private readonly ErpDbContext _db;
    private readonly ITransactionRunner _tx;
    private readonly ICurrentUser _user;
    private readonly IAuditService _audit;
    private readonly IAccountReferenceIntegrityService _integrity;
    private readonly IAccountService _accounts;

    public AccountMoveService(ErpDbContext db, ITransactionRunner tx, ICurrentUser user, IAuditService audit, IAccountReferenceIntegrityService integrity,
        IAccountService accounts)
    {
        _db = db; _tx = tx; _user = user; _audit = audit; _integrity = integrity; _accounts = accounts;
    }

    private sealed record Plan(AccountMovePreviewDto Preview, Account Root, Account NewParent, List<Account> Subtree, Dictionary<Guid, (string Code, int Level)> Target);

    public async Task<AccountMovePreviewDto> PreviewAsync(Guid accountId, AccountMoveRequest request, CancellationToken ct = default)
    {
        var integrity = await _integrity.GetAsync(ct);
        var plan = await PlanAsync(accountId, request, allocate: false, ct);
        plan.Preview.IntegrityPassed = integrity.Passed;
        if (!integrity.Passed) plan.Preview.Problems.Insert(0, string.Format(Messages.AccountMoveIntegrityFailed, integrity.IssueCount));
        plan.Preview.CanMove = plan.Preview.Problems.Count == 0;
        return plan.Preview;
    }

    public Task<AccountMovePreviewDto> MoveAsync(Guid accountId, AccountMoveRequest request, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            // فحص سلامة حي (يربط ما يمكن ربطه ويعيد قائمة المشاكل) ثم ربط حسابات النظام بمعرّفها قبل أي تغيير رمز
            var integrity = await _integrity.RunAsync(token);
            if (!integrity.Passed) throw new ConflictException(string.Format(Messages.AccountMoveIntegrityFailed, integrity.IssueCount));
            if (await SystemAccounts.BindMissingAsync(_db, token) > 0) await _db.SaveChangesAsync(token);

            var plan = await PlanAsync(accountId, request, allocate: true, token);
            if (plan.Preview.Problems.Count > 0) throw new ConflictException(string.Join(" ", plan.Preview.Problems));

            var root = plan.Root;
            var oldCodes = plan.Subtree.ToDictionary(a => a.Id, a => a.Code);
            // رمز جديد يساوي رمزاً قديماً لحساب آخر في المنقولين: مرور أول برموز مؤقتة فريدة فلا يتعارض الفهرس الفريد أثناء التبديل
            var collides = plan.Target.Any(t => oldCodes.Any(o => o.Key != t.Key && o.Value == t.Value.Code));
            if (collides)
            {
                foreach (var a in plan.Subtree) a.Code = TempPrefix + a.Id.ToString("N")[..20];
                foreach (var a in plan.Subtree.Where(a => a.Id != root.Id)) a.ParentCode = plan.Subtree.First(p => p.Id == a.ParentAccountId).Code;
                await _db.SaveChangesAsync(token);
            }

            foreach (var a in plan.Subtree)
            {
                var (code, level) = plan.Target[a.Id];
                a.Code = code;
                a.Level = level;
            }
            foreach (var a in plan.Subtree.Where(a => a.Id != root.Id)) a.ParentCode = plan.Subtree.First(p => p.Id == a.ParentAccountId).Code;
            root.ParentAccountId = plan.NewParent.Id;
            root.ParentCode = plan.NewParent.Code;
            await _db.SaveChangesAsync(token);

            var changes = plan.Subtree.Select(a => new { accountId = a.Id, oldCode = oldCodes[a.Id], newCode = a.Code }).ToList();
            var log = new AccountMoveLog
            {
                AccountId = root.Id, OldParentAccountId = plan.Preview.OldParentAccountId, NewParentAccountId = plan.NewParent.Id,
                OldCode = oldCodes[root.Id], NewCode = root.Code, Changes = JsonSerializer.Serialize(changes), AccountsRenumbered = changes.Count,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(), MovedBy = _user.Name ?? "system",
            };
            _db.Add(log);
            await _db.SaveChangesAsync(token);
            SystemAccounts.Invalidate(_db);
            AccountKeyResolver.Invalidate(_db.CurrentTenantId);
            await _audit.LogAsync("ACCOUNT_MOVED", nameof(Account), root.Id.ToString(),
                $"نقل الحساب {log.OldCode} إلى {log.NewCode} تحت {plan.NewParent.Code} ({changes.Count} حساب)", token);

            // حساب حركة صار تحت الأصول الثابتة المادية (فئة أصل): يُنشأ الناقص من حسابي إهلاكه في معاملة النقل
            foreach (var account in plan.Subtree) await FixedAssetAccounts.EnsureAsync(_db, _accounts, account, token);

            plan.Preview.IntegrityPassed = true;
            plan.Preview.CanMove = true;
            plan.Preview.MoveLogId = log.Id;
            return plan.Preview;
        }, ct);

    public async Task<List<AccountMoveLogDto>> HistoryAsync(Guid? accountId, CancellationToken ct = default)
        => await _db.Set<AccountMoveLog>().AsNoTracking()
            .Where(l => accountId == null || l.AccountId == accountId)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AccountMoveLogDto
            {
                Id = l.Id, AccountId = l.AccountId, OldCode = l.OldCode, NewCode = l.NewCode, OldParentAccountId = l.OldParentAccountId,
                NewParentAccountId = l.NewParentAccountId, AccountsRenumbered = l.AccountsRenumbered, Changes = l.Changes, Reason = l.Reason,
                MovedBy = l.MovedBy, CreatedAt = l.CreatedAt,
            }).ToListAsync(ct);

    /// <summary>
    /// خطة النقل: الحساب وأبناؤه بالشجرة الفعلية (ParentAccountId)، ورمز كل منهم ومستواه بعد النقل، والمشاكل التي تمنعه.
    /// <paramref name="allocate"/> = false للمعاينة: الرمز التالي يُقرأ ولا يُصرف من العدّاد.
    /// </summary>
    private async Task<Plan> PlanAsync(Guid accountId, AccountMoveRequest request, bool allocate, CancellationToken ct)
    {
        var chart = await _db.Set<Account>().ToListAsync(ct);
        var root = chart.FirstOrDefault(a => a.Id == accountId) ?? throw new NotFoundException(Messages.AccountNotFound);
        var newParent = chart.FirstOrDefault(a => a.Id == request.NewParentAccountId) ?? throw new NotFoundException(Messages.ParentAccountNotFound);

        var children = chart.Where(a => a.ParentAccountId != null).ToLookup(a => a.ParentAccountId!.Value);
        var subtree = new List<Account>();
        var queue = new Queue<Account>(new[] { root });
        var seen = new HashSet<Guid>();
        while (queue.Count > 0)
        {
            var a = queue.Dequeue();
            if (!seen.Add(a.Id)) continue;
            subtree.Add(a);
            foreach (var c in children[a.Id]) queue.Enqueue(c);
        }

        var preview = new AccountMovePreviewDto
        {
            AccountId = root.Id, OldCode = root.Code, OldParentAccountId = root.ParentAccountId,
            NewParentAccountId = newParent.Id, NewParentCode = newParent.Code,
        };
        var problems = preview.Problems;
        if (seen.Contains(newParent.Id)) problems.Add(Messages.AccountMoveIntoOwnSubtree);
        if (!newParent.IsGroup) problems.Add(Messages.ParentAccountMustBeGroup);
        if (newParent.Type != root.Type) problems.Add(Messages.AccountTypeMustMatchParent);
        // الأصول الثابتة: الفئة لا تخرج من الأصول الثابتة المادية، وحسابا الإهلاك المرتبطان يبقيان تحت مجموعتيهما
        problems.AddRange(FixedAssetAccounts.MoveProblems(_db, chart, root, newParent, subtree));

        var newCode = request.NewCode?.Trim();
        if (string.IsNullOrEmpty(newCode))
            newCode = problems.Count > 0 ? root.Code : await NextCodeAsync(root, chart, newParent, allocate, ct);
        else if (!newCode.All(char.IsAsciiDigit) || !newCode.StartsWith(newParent.Code, StringComparison.Ordinal) || newCode.Length <= newParent.Code.Length)
            problems.Add(string.Format(Messages.AccountMoveCodeInvalid, newCode, newParent.Code));
        if (root.ParentAccountId == newParent.Id && newCode == root.Code) problems.Add(Messages.AccountMoveNoChange);

        // الأبناء: بادئة الرمز القديم تُستبدل بالجديد، والمستوى يتحرك بفرق مستوى الحساب
        var levelDelta = newParent.Level + 1 - root.Level;
        var target = new Dictionary<Guid, (string Code, int Level)>();
        foreach (var a in subtree)
        {
            var code = a.Id == root.Id ? newCode
                : a.Code.StartsWith(root.Code, StringComparison.Ordinal) ? newCode + a.Code[root.Code.Length..] : a.Code;
            target[a.Id] = (code, a.Level + levelDelta);
            preview.Items.Add(new AccountRenumberItemDto
            {
                AccountId = a.Id, NameAr = a.NameAr, OldCode = a.Code, NewCode = code, OldLevel = a.Level, NewLevel = a.Level + levelDelta, Balance = a.Balance,
            });
        }
        preview.NewCode = newCode;

        var outside = chart.Where(a => !seen.Contains(a.Id)).Select(a => a.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var taken in target.Values.Select(t => t.Code).Where(outside.Contains).Distinct())
            problems.Add(string.Format(Messages.AccountMoveCodeTaken, taken));
        if (target.Values.Select(t => t.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() != target.Count)
            problems.Add(string.Format(Messages.AccountMoveCodeTaken, newCode));

        preview.CanMove = problems.Count == 0;
        return new Plan(preview, root, newParent, subtree, target);
    }

    /// <summary>الرمز التالي تحت الأب الجديد بعرض لاحقة الحساب الحالية (أو تسلسل الصناديق/البنوك إن كان الأب مجموعتهما).</summary>
    private async Task<string> NextCodeAsync(Account root, List<Account> chart, Account newParent, bool allocate, CancellationToken ct)
    {
        if (await TreasuryAccounts.IsNumberedGroupAsync(_db, newParent.Code, ct))
            return allocate ? await TreasuryAccounts.NextCodeAsync(_db, newParent.Code, ct)
                : await TreasuryAccounts.PeekCodeAsync(_db, newParent.Code, ct) ?? newParent.Code;
        var oldParent = root.ParentAccountId is { } p ? chart.FirstOrDefault(a => a.Id == p) : null;
        var width = oldParent != null && root.Code.StartsWith(oldParent.Code, StringComparison.Ordinal) && root.Code.Length > oldParent.Code.Length
            ? root.Code.Length - oldParent.Code.Length : 2;
        var key = HierarchicalCodes.AccountChildKey(newParent.Code, width);
        return allocate
            ? await HierarchicalCodes.NextAccountChildAsync(_db, newParent.Code, width, Messages.SubAccountCodesExhausted, ct)
            : await HierarchicalCodes.PeekAsync(_db, key, newParent.Code, width, _db.Set<Account>().Select(a => a.Code), ct) ?? newParent.Code;
    }
}
