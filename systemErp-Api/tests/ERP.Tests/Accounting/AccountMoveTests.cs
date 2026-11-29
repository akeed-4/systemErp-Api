using ERP.Core.Models.Accounting;
using ERP.Core.Models.CarShowroom;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// نقل الحساب إلى أب جديد وإعادة ترقيمه هو وأبنائه (docs/accountid-migration، المرحلة 8): المعرّفات والأرصدة والقيود كما هي،
/// وسطر القيد يحتفظ بلقطة رمزه، والتقارير بالرمز الجديد تحمل التاريخ كله، والمراجع تتبع بالمعرّف، ويُرفض قبل اجتياز فحص السلامة.
/// </summary>
[Collection("api")]
public class AccountMoveTests : TestBase
{
    public AccountMoveTests(ErpFactory f) : base(f) { }

    private async Task<T> WithDbAsync<T>(Guid tenant, Func<ErpDbContext, Task<T>> work)
    {
        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(tenant);
        return await work(scope.ServiceProvider.GetRequiredService<ErpDbContext>());
    }

    private static async Task<Guid> AccountAsync(Client api, string code, string parent, bool group, string type = "expense")
    {
        var r = await api.Post("/accounts", new { code, nameAr = "حساب " + code, nameEn = "A" + code, type, parentCode = parent, isDebitNature = true, isGroup = group });
        Assert.Equal(201, r.Status);
        return Guid.Parse(r.Data!["id"].S());
    }

    [Fact]
    public async Task Moving_a_group_renumbers_it_and_its_children_and_keeps_balances_entries_and_history()
    {
        var api = await NewTenantAsync();
        var oldGroup = await AccountAsync(api, "5901", "5", group: true);
        var leaf = await AccountAsync(api, "590101", "5901", group: false);
        var newParent = await AccountAsync(api, "5902", "5", group: true);
        Assert.Equal(200, (await api.Post("/journalentries", new { date = DateTime.UtcNow, description = "مصروف",
            lines = new[] { new { accountCode = "590101", debit = 75m, credit = 0m }, new { accountCode = "1111", debit = 0m, credit = 75m } } })).Status);
        await WithDbAsync(api.TenantId, async db =>
        {
            db.Add(new ExpenseType { Code = "ET1", NameAr = "نوع", NameEn = "T", AccountCode = "590101" });
            return await db.SaveChangesAsync();
        });
        var trialBefore = Totals(await api.Get("/reports/TrialBalance"));
        var balanceBefore = (await api.Get($"/accounts/{leaf}")).Data!["balance"].D();

        var preview = (await api.Post($"/accounts/{oldGroup}/move/preview", new { newParentAccountId = newParent })).Data!;
        Assert.True(preview["canMove"]!.GetValue<bool>(), preview.ToJsonString());
        var newCode = preview["newCode"].S();
        Assert.StartsWith("5902", newCode);
        var items = preview["items"]!.AsArray();
        Assert.Equal(2, items.Count);
        Assert.Contains(items, i => i!["oldCode"].S() == "590101" && i["newCode"].S() == newCode + "01");

        var moved = await api.Post($"/accounts/{oldGroup}/move", new { newParentAccountId = newParent, reason = "إعادة تنظيم" });
        Assert.Equal(200, moved.Status);

        var leafAfter = (await api.Get($"/accounts/{leaf}")).Data!;
        Assert.Equal(newCode + "01", leafAfter["code"].S());
        Assert.Equal(newCode, leafAfter["parentCode"].S());
        Assert.Equal(balanceBefore, leafAfter["balance"].D());
        Assert.Equal(trialBefore, Totals(await api.Get("/reports/TrialBalance")));

        var (line, expense, group, log) = await WithDbAsync(api.TenantId, async db => (
            await db.Set<JournalEntryLine>().AsNoTracking().FirstAsync(l => l.AccountId == leaf),
            await db.Set<ExpenseType>().AsNoTracking().FirstAsync(x => x.Code == "ET1"),
            await db.Set<Account>().AsNoTracking().FirstAsync(a => a.Id == oldGroup),
            await db.Set<AccountMoveLog>().AsNoTracking().FirstAsync(l => l.AccountId == oldGroup)));
        Assert.Equal("590101", line.AccountCode); // لقطة تاريخية لا تتغير
        Assert.Equal(75m, line.Debit);
        Assert.Equal((newCode + "01", leaf), (expense.AccountCode, expense.AccountId!.Value));
        Assert.Equal(newParent, group.ParentAccountId);
        Assert.Equal(("5901", newCode, 2), (log.OldCode, log.NewCode, log.AccountsRenumbered));

        // كشف الحساب برمزه الجديد يحمل الحركة القديمة، والرمز القديم لا حساب له
        var statement = (await api.Get($"/reports/AccountStatement/{newCode}01")).Data!;
        Assert.Equal(75m, statement["periodDebit"].D());
        Assert.Equal(75m, statement["closingBalance"].D());
        Assert.True((await api.Post("/accounts/reference-integrity/run")).Data!["passed"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Moving_the_main_cash_box_keeps_cash_sales_posting_to_it()
    {
        var api = await NewTenantAsync();
        var cash = (await api.Get("/accounts/ByCode/1111")).Data!;
        var banks = (await api.Get("/accounts/ByCode/110")).Data!;
        var moved = await api.Post($"/accounts/{cash["id"].S()}/move", new { newParentAccountId = banks["id"].S(), newCode = "11099" });
        Assert.Equal(200, moved.Status);

        var product = await SeedProductAsync(api);
        Assert.Equal(201, (await api.PostInvoice(new { kind = "sales", invoiceType = "simplified", paymentMethod = "cash",
            items = new[] { new { itemId = product, quantity = 1, unitPrice = 100, vatRate = 15 } } })).Status);
        Assert.Equal(115m, (await api.Get($"/accounts/{cash["id"].S()}")).Data!["balance"].D());
        // لا حساب جديد أُعيد إنشاؤه بالرمز القديم
        Assert.False(await WithDbAsync(api.TenantId, db => db.Set<Account>().AnyAsync(a => a.Code == "1111")));
    }

    /// <summary>
    /// التصنيف المستقل (المرحلة 5): أصل برمز لا يبدأ بـ 12 مصنَّف «غير متداول» يظهر في الأصول غير المتداولة ويرثه ابنه،
    /// ونقل مجموعة الأصول غير المتداولة 12 إلى رمز آخر لا يغيّر تصنيف أبنائها في القائمة.
    /// </summary>
    [Fact]
    public async Task Statement_classification_follows_the_account_not_its_code()
    {
        var api = await NewTenantAsync();
        var group = await api.Post("/accounts", new { code = "1301", nameAr = "استثمارات", nameEn = "Investments", type = "asset", parentCode = "1",
            isDebitNature = true, isGroup = true, statementSection = "non_current_asset" });
        Assert.Equal(201, group.Status);
        Assert.Equal(201, (await api.Post("/accounts", new { code = "130101", nameAr = "استثمار", nameEn = "Inv", type = "asset", parentCode = "1301", isDebitNature = true })).Status);
        Assert.Equal(200, (await api.Post("/journalentries", new { date = DateTime.UtcNow, description = "استثمار",
            lines = new[] { new { accountCode = "130101", debit = 500m, credit = 0m }, new { accountCode = "31", debit = 0m, credit = 500m } } })).Status);

        var position = (await api.Get("/financialstatements/FinancialPosition")).Data!;
        Assert.Equal(500m, position["nonCurrentAssets"]!["total"].D());

        // تعديل الحساب من نموذج لا يرسل التصنيف لا يمسحه
        var id = group.Data!["id"].S();
        Assert.Equal(200, (await api.Put($"/accounts/{id}", new { code = "1301", nameAr = "استثمارات طويلة", nameEn = "Investments", type = "asset", parentCode = "1", isDebitNature = true, isGroup = true })).Status);
        Assert.Equal("non_current_asset", (await api.Get($"/accounts/{id}")).Data!["statementSection"].S());
    }

    [Fact]
    public async Task Move_is_rejected_before_the_integrity_check_passes_and_under_its_own_children()
    {
        var api = await NewTenantAsync();
        var group = await AccountAsync(api, "5901", "5", group: true);
        var child = await AccountAsync(api, "590101", "5901", group: true);
        var target = await AccountAsync(api, "5902", "5", group: true);

        var cycle = (await api.Post($"/accounts/{group}/move/preview", new { newParentAccountId = child })).Data!;
        Assert.False(cycle["canMove"]!.GetValue<bool>());
        Assert.Equal(409, (await api.Post($"/accounts/{group}/move", new { newParentAccountId = child })).Status);

        await WithDbAsync(api.TenantId, async db =>
        {
            db.Add(new ExpenseType { Code = "ORPH", NameAr = "يتيم", NameEn = "O", AccountCode = "NOPE" });
            return await db.SaveChangesAsync();
        });
        Assert.Equal(409, (await api.Post($"/accounts/{group}/move", new { newParentAccountId = target })).Status);
        Assert.Equal("5901", (await api.Get($"/accounts/{group}")).Data!["code"].S());
    }
}
