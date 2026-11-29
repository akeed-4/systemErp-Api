using System.Collections.Concurrent;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Service.Data;

/// <summary>
/// اتساق مرجع الحساب (الرمز ↔ المعرّف) عند كل حفظ أثناء الانتقال (docs/accountid-migration، المرحلة 2، القرار 10):
/// <list type="bullet">
/// <item>يُكمَّل الطرف الناقص فقط: رمز بلا معرّف ← معرّف حساب المنشأة نفسها، ومعرّف بلا رمز ← رمز الحساب (واسمه في اللقطة إن كان فارغاً).</item>
/// <item>الحقل المعدَّل صراحة هو المقصود: تعديل الرمز وحده يعيد حل المعرّف، وتعديل المعرّف وحده يعيد كتابة الرمز.</item>
/// <item>تعارض صريح (رمز ومعرّف مُعطيان أو معدَّلان معاً لحسابين مختلفين) يرفض الحفظ ولا يُصحَّح بصمت؛ ومعرّف لحساب غير موجود في المنشأة مرفوض.</item>
/// <item>تغيير رمز حساب يُرفض قبل اجتياز فحص السلامة، وإن مرّ تتبعه مراجع الربط بالمعرّف (لا بالرمز)، واللقطات التاريخية (سطر القيد) لا تُمس.</item>
/// </list>
/// رمز لا يطابق حساباً يبقى بلا معرّف كما كان قبل التحول (يُرصد في فحص السلامة)، فلا يُخمَّن حساب بديل.
/// </summary>
internal static class AccountReferenceSync
{
    private sealed record AccountInfo(Guid Id, Guid TenantId, string Code, string NameAr);

    private static readonly ConcurrentDictionary<Type, AccountReference[]> ByType = new();

    internal static AccountReference[] ReferencesOf(Type type)
        => ByType.GetOrAdd(type, t => AccountReferences.All.Where(r => r.Entity.IsAssignableFrom(t)).ToArray());

    private static string Key(string code) => code.TrimEnd();
    private static readonly StringComparer CodeComparer = StringComparer.OrdinalIgnoreCase;

    public static async Task ApplyAsync(ErpDbContext db, CancellationToken ct)
    {
        await CascadeRenamesAsync(db, ct);

        var entries = db.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified && ReferencesOf(e.Metadata.ClrType).Length > 0)
            .ToList();
        if (entries.Count == 0) return;

        // ما يحتاج بحثاً: رموز تُحل ومعرّفات يُتحقق منها أو يُقرأ رمزها
        var codes = new HashSet<string>(CodeComparer);
        var ids = new HashSet<Guid>();
        var tenants = new HashSet<Guid>();
        foreach (var entry in entries)
            foreach (var r in ReferencesOf(entry.Metadata.ClrType))
            {
                var (code, id, codeChanged, idChanged) = Read(entry, r);
                if (!codeChanged && !idChanged) continue;
                tenants.Add(TenantOf(entry));
                if (!string.IsNullOrEmpty(code)) codes.Add(Key(code));
                if (id.HasValue) ids.Add(id.Value);
            }
        if (codes.Count == 0 && ids.Count == 0) return;

        var accounts = await LoadAccountsAsync(db, tenants, codes, ids, ct);
        var byId = accounts.ToDictionary(a => a.Id);
        var byCode = accounts.GroupBy(a => (a.TenantId, Key(a.Code))).ToDictionary(g => g.Key, g => g.First());

        foreach (var entry in entries)
        {
            var tenant = TenantOf(entry);
            foreach (var r in ReferencesOf(entry.Metadata.ClrType))
            {
                var (code, id, codeChanged, idChanged) = Read(entry, r);
                if (!codeChanged && !idChanged) continue;
                var added = entry.State == EntityState.Added;
                var hasCode = !string.IsNullOrEmpty(code);

                AccountInfo? target = null;
                if (id.HasValue && (!byId.TryGetValue(id.Value, out target) || target.TenantId != tenant))
                    throw new ValidationFailedException(string.Format(Messages.AccountReferenceNotFound, entry.Metadata.ClrType.Name, r.IdProperty));

                if (added ? (hasCode && id.HasValue) : (codeChanged && idChanged))
                {
                    // الحقلان مُعطيان معاً: يجب أن يدلا على الحساب نفسه
                    if (id.HasValue && hasCode && !CodeComparer.Equals(Key(target!.Code), Key(code!)))
                        throw new ConflictException(string.Format(Messages.AccountReferenceConflict, entry.Metadata.ClrType.Name, r.IdProperty, target.Code, code));
                    if (id.HasValue && !hasCode) SetCode(entry, r, target!);
                    else if (!id.HasValue && hasCode) SetId(entry, r, byCode.GetValueOrDefault((tenant, Key(code!)))?.Id);
                }
                else if (added ? !id.HasValue : codeChanged)
                    SetId(entry, r, hasCode ? byCode.GetValueOrDefault((tenant, Key(code!)))?.Id : null);
                else if (target != null) SetCode(entry, r, target);
                else ClearCode(entry, r);
            }
        }
    }

    private static (string? Code, Guid? Id, bool CodeChanged, bool IdChanged) Read(EntityEntry entry, AccountReference r)
    {
        var code = entry.Property(r.CodeProperty);
        var id = entry.Property(r.IdProperty);
        var added = entry.State == EntityState.Added;
        // معرّف أُفرغ والرمز لم يتغير: لم يُرسَل (عميل قديم أو نسخ DTO بلا الحقل)، لا مسح؛ المسح يكون بإفراغ الرمز
        if (!added && id.IsModified && id.CurrentValue == null && id.OriginalValue != null
            && (!code.IsModified || Equals(code.OriginalValue, code.CurrentValue)) && !string.IsNullOrEmpty((string?)code.CurrentValue))
        {
            id.CurrentValue = id.OriginalValue;
            id.IsModified = false;
        }
        return ((string?)code.CurrentValue, (Guid?)id.CurrentValue,
            added || (code.IsModified && !Equals(code.OriginalValue, code.CurrentValue)),
            added || (id.IsModified && !Equals(id.OriginalValue, id.CurrentValue)));
    }

    private static Guid TenantOf(EntityEntry entry) => (Guid)entry.Property(nameof(BaseEntity.TenantId)).CurrentValue!;

    private static void SetId(EntityEntry entry, AccountReference r, Guid? id)
    {
        var p = entry.Property(r.IdProperty);
        if (!Equals(p.CurrentValue, id)) p.CurrentValue = id;
    }

    private static void SetCode(EntityEntry entry, AccountReference r, AccountInfo account)
    {
        var p = entry.Property(r.CodeProperty);
        if (!Equals(p.CurrentValue, account.Code)) p.CurrentValue = account.Code;
        // اسم اللقطة (سطر القيد، التسوية البنكية، طريقة الدفع) يُملأ إن كان فارغاً فقط
        var nameProperty = entry.Metadata.FindProperty(r.CodeProperty.EndsWith("Code") ? r.CodeProperty[..^4] + "Name" : r.CodeProperty + "Name");
        if (nameProperty?.ClrType == typeof(string))
        {
            var name = entry.Property(nameProperty.Name);
            if (string.IsNullOrEmpty((string?)name.CurrentValue)) name.CurrentValue = account.NameAr;
        }
    }

    private static void ClearCode(EntityEntry entry, AccountReference r)
    {
        var p = entry.Property(r.CodeProperty);
        var cleared = p.Metadata.IsNullable ? null : string.Empty;
        if (!Equals(p.CurrentValue, cleared)) p.CurrentValue = cleared;
    }

    /// <summary>الحسابات المطلوبة من القاعدة، مع تغليب القيم المتتبَّعة في هذا الحفظ (حساب جديد أو أُعيد ترقيمه أو حُذف).</summary>
    private static async Task<List<AccountInfo>> LoadAccountsAsync(ErpDbContext db, HashSet<Guid> tenants, HashSet<string> codes, HashSet<Guid> ids, CancellationToken ct)
    {
        var codeList = codes.ToList();
        var idList = ids.ToList();
        var tenantList = tenants.ToList();
        var stored = await db.Set<Account>().IgnoreQueryFilters().AsNoTracking()
            .Where(a => tenantList.Contains(a.TenantId) && (codeList.Contains(a.Code) || idList.Contains(a.Id)))
            .Select(a => new AccountInfo(a.Id, a.TenantId, a.Code, a.NameAr))
            .ToListAsync(ct);
        var tracked = db.ChangeTracker.Entries<Account>().ToDictionary(e => e.Entity.Id);
        var result = stored.Where(a => !tracked.ContainsKey(a.Id)).ToList();
        result.AddRange(tracked.Values.Where(e => e.State != EntityState.Deleted && e.State != EntityState.Detached)
            .Select(e => new AccountInfo(e.Entity.Id, e.Entity.TenantId, e.Entity.Code, e.Entity.NameAr)));
        return result;
    }

    /// <summary>
    /// رمز حساب قائم تغيّر: يُرفض قبل اجتياز فحص السلامة (لا مراجع غير محلولة في المنشأة، ولا مرجع بالرمز القديم غير مربوط بالحساب)،
    /// ثم تُحمَّل مراجع الربط والشجرة التي معرّفها الحساب ويُكتب فيها الرمز الجديد (لا بالرمز القديم). سطر القيد لقطة لا يُمس.
    /// </summary>
    private static async Task CascadeRenamesAsync(ErpDbContext db, CancellationToken ct)
    {
        var renamed = db.ChangeTracker.Entries<Account>()
            .Where(e => e.State == EntityState.Modified && e.Property(a => a.Code).IsModified
                        && !CodeComparer.Equals(Key(e.Property(a => a.Code).OriginalValue ?? ""), Key(e.Entity.Code)))
            .ToList();
        foreach (var entry in renamed)
        {
            var account = entry.Entity;
            var oldCode = entry.Property(a => a.Code).OriginalValue;
            var issues = await db.Set<AccountRefMigrationIssue>().IgnoreQueryFilters().CountAsync(i => i.TenantId == account.TenantId, ct);
            if (issues > 0) throw new ConflictException(string.Format(Messages.AccountCodeChangeBlockedByIntegrity, oldCode, issues));
            // حساب نظام برمزه الافتراضي: يُربط بمعرّفه قبل التغيير فيتبعه مفتاحه
            await ERP.Service.Services.Accounting.SystemAccounts.BindBeforeRenameAsync(db, account, oldCode, ct);

            foreach (var (type, r) in LinkTypes(db))
            {
                if (await AnyUnlinkedAsync(db, type, r, account.TenantId, oldCode, account.Id, ct))
                    throw new ConflictException(string.Format(Messages.AccountCodeChangeBlockedByReference, oldCode, $"{type.ClrType.Name}.{r.CodeProperty}"));
                foreach (var referencing in await ReferencingAsync(db, type, r, account.TenantId, account.Id, ct))
                {
                    var code = db.Entry(referencing).Property(r.CodeProperty);
                    if (!Equals(code.CurrentValue, account.Code)) code.CurrentValue = account.Code;
                }
            }
        }
    }

    private static IEnumerable<(IEntityType Type, AccountReference Reference)> LinkTypes(ErpDbContext db)
        => db.Model.GetEntityTypes()
            .Where(t => !t.ClrType.IsAbstract && !t.IsOwned())
            .SelectMany(t => ReferencesOf(t.ClrType).Where(r => r.Kind != AccountReferenceKind.Snapshot).Select(r => (t, r)));

    private static Task<bool> AnyUnlinkedAsync(ErpDbContext db, IEntityType type, AccountReference r, Guid tenant, string oldCode, Guid accountId, CancellationToken ct)
        => (Task<bool>)AnyUnlinkedMethod.MakeGenericMethod(type.ClrType).Invoke(null, new object[] { db, r, tenant, oldCode, accountId, ct })!;

    private static Task<List<object>> ReferencingAsync(ErpDbContext db, IEntityType type, AccountReference r, Guid tenant, Guid accountId, CancellationToken ct)
        => (Task<List<object>>)ReferencingMethod.MakeGenericMethod(type.ClrType).Invoke(null, new object[] { db, r, tenant, accountId, ct })!;

    private static readonly System.Reflection.MethodInfo AnyUnlinkedMethod = typeof(AccountReferenceSync)
        .GetMethod(nameof(AnyUnlinkedCoreAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
    private static readonly System.Reflection.MethodInfo ReferencingMethod = typeof(AccountReferenceSync)
        .GetMethod(nameof(ReferencingCoreAsync), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    private static Task<bool> AnyUnlinkedCoreAsync<T>(ErpDbContext db, AccountReference r, Guid tenant, string oldCode, Guid accountId, CancellationToken ct) where T : class
        => db.Set<T>().IgnoreQueryFilters().AnyAsync(e => EF.Property<Guid>(e, nameof(BaseEntity.TenantId)) == tenant
            && EF.Property<string>(e, r.CodeProperty) == oldCode
            && (EF.Property<Guid?>(e, r.IdProperty) == null || EF.Property<Guid?>(e, r.IdProperty) != accountId), ct);

    private static async Task<List<object>> ReferencingCoreAsync<T>(ErpDbContext db, AccountReference r, Guid tenant, Guid accountId, CancellationToken ct) where T : class
        => (await db.Set<T>().IgnoreQueryFilters()
            .Where(e => EF.Property<Guid>(e, nameof(BaseEntity.TenantId)) == tenant && EF.Property<Guid?>(e, r.IdProperty) == accountId)
            .ToListAsync(ct)).Cast<object>().ToList();
}
