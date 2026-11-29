using ERP.Core.Models.Accounting;
using ERP.Core.Models.CarShowroom;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// اتساق مرجع الحساب عند الحفظ وفحص السلامة (docs/accountid-migration، المرحلة 2): الطرف الناقص يُكمَّل، والتعارض يُرفض ولا يُصحَّح بصمت،
/// ولا يُربط سجل بحساب منشأة أخرى، وتغيير رمز حساب تتبعه مراجعه بالمعرّف وسطر القيد يحتفظ بلقطته، ويُمنع قبل اجتياز فحص السلامة.
/// </summary>
[Collection("api")]
public class AccountIdConsistencyTests : TestBase
{
    public AccountIdConsistencyTests(ErpFactory f) : base(f) { }

    private async Task<T> WithDbAsync<T>(Guid tenant, Func<ErpDbContext, Task<T>> work)
    {
        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(tenant);
        return await work(scope.ServiceProvider.GetRequiredService<ErpDbContext>());
    }

    private Task<Account> AccountAsync(Guid tenant, string code) => WithDbAsync(tenant, db => db.Set<Account>().AsNoTracking().FirstAsync(a => a.Code == code));

    /// <summary>
    /// تأسيس المنشأة وفاتورة مرحّلة وعميل: كل مرجع بالرمز في المنشأة له معرّف الحساب نفسه، بلا حاجة لفحص السلامة،
    /// وفحص السلامة بعدها نظيف.
    /// </summary>
    [Fact]
    public async Task Normal_flows_store_the_account_id_with_every_code_reference()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api);
        Assert.Equal(201, (await api.PostInvoice(new { kind = "sales", invoiceType = "simplified", paymentMethod = "cash",
            items = new[] { new { itemId = product, quantity = 1, unitPrice = 100, vatRate = 15 } } })).Status);
        Assert.Equal(201, (await api.Post("/customers", new { nameAr = "عميل", nameEn = "C", phone = "0500000000" })).Status);

        var unresolved = await WithDbAsync(api.TenantId, async db =>
        {
            var found = new List<string>();
            foreach (var (table, code, id, _) in ERP.Service.Services.Accounting.AccountReferenceIntegrityService.Columns(db.Model))
            {
                var n = await db.Database.SqlQueryRaw<int>(
                    $"SELECT COUNT(*) AS [Value] FROM [{table}] t LEFT JOIN [Account] a ON a.[Id] = t.[{id}] " +
                    $"WHERE t.[TenantId] = @t AND ((t.[{code}] <> N'' AND t.[{id}] IS NULL) OR (t.[{id}] IS NOT NULL AND a.[Code] <> t.[{code}]))",
                    new SqlParameter("@t", api.TenantId)).SingleAsync();
                if (n > 0) found.Add($"{table}.{code}: {n}");
            }
            return found;
        });
        Assert.Empty(unresolved);

        var lines = await WithDbAsync(api.TenantId, db => db.Set<JournalEntryLine>().AsNoTracking().ToListAsync());
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.NotNull(l.AccountId));

        var report = (await api.Post("/accounts/reference-integrity/run")).Data!;
        Assert.True(report["passed"]!.GetValue<bool>());
        Assert.Equal(0, report["issueCount"].D());
    }

    [Fact]
    public async Task Missing_side_is_completed_and_a_conflict_is_rejected_not_hidden()
    {
        var api = await NewTenantAsync();
        var cash = await AccountAsync(api.TenantId, "1111");
        var sales = await AccountAsync(api.TenantId, "411");

        // المعرّف وحده: يُكمَّل الرمز (والاسم الفارغ في اللقطة)
        var type = await WithDbAsync(api.TenantId, async db =>
        {
            var e = new ExpenseType { Code = Guid.NewGuid().ToString("N")[..8], NameAr = "نوع", NameEn = "T", AccountId = cash.Id };
            db.Add(e);
            await db.SaveChangesAsync();
            return e;
        });
        Assert.Equal("1111", type.AccountCode);

        // الرمز وحده بعد ذلك: يعيد حل المعرّف
        var moved = await WithDbAsync(api.TenantId, async db =>
        {
            var e = await db.Set<ExpenseType>().FirstAsync(x => x.Id == type.Id);
            e.AccountCode = "411";
            await db.SaveChangesAsync();
            return e;
        });
        Assert.Equal(sales.Id, moved.AccountId);

        // الحقلان معدَّلان معاً لحسابين مختلفين: يُرفض الحفظ ولا يتغير شيء
        var customers = await AccountAsync(api.TenantId, "112");
        var error = await Assert.ThrowsAsync<ERP.Core.Contracts.Shared.ConflictException>(() => WithDbAsync(api.TenantId, async db =>
        {
            var e = await db.Set<ExpenseType>().FirstAsync(x => x.Id == type.Id);
            e.AccountCode = "1111";
            e.AccountId = customers.Id;
            return await db.SaveChangesAsync();
        }));
        Assert.Contains("112", error.Message);
        Assert.Contains("1111", error.Message);
        var stored = await WithDbAsync(api.TenantId, db => db.Set<ExpenseType>().AsNoTracking().FirstAsync(x => x.Id == type.Id));
        Assert.Equal(("411", sales.Id), (stored.AccountCode, stored.AccountId));
    }

    [Fact]
    public async Task A_record_cannot_reference_another_tenants_account()
    {
        var a = await NewTenantAsync();
        var b = await NewTenantAsync();
        var foreign = await AccountAsync(b.TenantId, "1111");

        await Assert.ThrowsAsync<ERP.Core.Contracts.Shared.ValidationFailedException>(() => WithDbAsync(a.TenantId, async db =>
        {
            db.Add(new ExpenseType { Code = Guid.NewGuid().ToString("N")[..8], NameAr = "نوع", NameEn = "T", AccountId = foreign.Id });
            return await db.SaveChangesAsync();
        }));

        // الرمز نفسه في المنشأة أ يُحل إلى حسابها هي لا حساب ب
        var own = await WithDbAsync(a.TenantId, async db =>
        {
            var e = new ExpenseType { Code = Guid.NewGuid().ToString("N")[..8], NameAr = "نوع", NameEn = "T", AccountCode = "1111" };
            db.Add(e);
            await db.SaveChangesAsync();
            return e;
        });
        Assert.Equal((await AccountAsync(a.TenantId, "1111")).Id, own.AccountId);
        Assert.NotEqual(foreign.Id, own.AccountId);
    }

    /// <summary>
    /// تغيير رمز حساب: مراجع الربط بمعرّفه تتبع الرمز الجديد (والأبناء ParentCode)، وسطر القيد يحتفظ بالرمز التاريخي.
    /// ومع مرجع غير محلول في فحص السلامة يُرفض التغيير.
    /// </summary>
    [Fact]
    public async Task Code_change_follows_references_by_id_and_is_blocked_until_integrity_passes()
    {
        var api = await NewTenantAsync();
        var group = await api.Post("/accounts", new { code = "5901", nameAr = "مجموعة", nameEn = "G", type = "expense", parentCode = "5", isDebitNature = true, isGroup = true });
        Assert.Equal(201, group.Status);
        Assert.Equal(201, (await api.Post("/accounts", new { code = "590101", nameAr = "فرعي", nameEn = "S", type = "expense", parentCode = "5901", isDebitNature = true })).Status);
        var groupId = Guid.Parse(group.Data!["id"].S());
        await WithDbAsync(api.TenantId, async db =>
        {
            db.Add(new ExpenseType { Code = Guid.NewGuid().ToString("N")[..8], NameAr = "نوع", NameEn = "T", AccountCode = "5901" });
            return await db.SaveChangesAsync();
        });

        // مشكلة غير محلولة في المنشأة: تغيير الرمز مرفوض
        await WithDbAsync(api.TenantId, async db =>
        {
            db.Add(new ExpenseType { Code = Guid.NewGuid().ToString("N")[..8], NameAr = "يتيم", NameEn = "O", AccountCode = "NOPE" });
            return await db.SaveChangesAsync();
        });
        var report = (await api.Post("/accounts/reference-integrity/run")).Data!;
        Assert.False(report["passed"]!.GetValue<bool>());
        var blocked = await api.Put($"/accounts/{groupId}", new { code = "5902", nameAr = "مجموعة", nameEn = "G", type = "expense", parentCode = "5", isDebitNature = true, isGroup = true });
        Assert.Equal(409, blocked.Status);

        // إصلاح المرجع اليتيم ثم الفحص: يمر التغيير وتتبعه المراجع بالمعرّف
        await WithDbAsync(api.TenantId, async db =>
        {
            var orphan = await db.Set<ExpenseType>().FirstAsync(x => x.AccountCode == "NOPE");
            orphan.AccountCode = null;
            return await db.SaveChangesAsync();
        });
        Assert.True((await api.Post("/accounts/reference-integrity/run")).Data!["passed"]!.GetValue<bool>());
        var renamed = await api.Put($"/accounts/{groupId}", new { code = "5902", nameAr = "مجموعة", nameEn = "G", type = "expense", parentCode = "5", isDebitNature = true, isGroup = true });
        Assert.Equal(200, renamed.Status);

        var (expense, child) = await WithDbAsync(api.TenantId, async db => (
            await db.Set<ExpenseType>().AsNoTracking().FirstAsync(x => x.AccountId == groupId),
            await db.Set<Account>().AsNoTracking().FirstAsync(x => x.ParentAccountId == groupId)));
        Assert.Equal("5902", expense.AccountCode);
        Assert.Equal("5902", child.ParentCode);
        Assert.True((await api.Post("/accounts/reference-integrity/run")).Data!["passed"]!.GetValue<bool>());
    }
}
