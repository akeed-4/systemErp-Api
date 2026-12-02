using System.Text.Json.Nodes;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;
using ERP.Service.Services.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// الحسابات المولَّدة آلياً (حسابات النظام) لا تُحذف أبداً، رئيسية كانت أو فرعية؛ وفئة أصل تحت «الأصول الثابتة» (12) مباشرة
/// تأخذ حسابي إهلاكها.
/// </summary>
[Collection("api")]
public class SystemAccountDeleteTests : TestBase
{
    public SystemAccountDeleteTests(ErpFactory f) : base(f) { }

    private async Task<T> WithDbAsync<T>(Guid tenant, Func<ErpDbContext, Task<T>> work)
    {
        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(tenant);
        return await work(scope.ServiceProvider.GetRequiredService<ErpDbContext>());
    }

    private static async Task<JsonNode?> ByCodeAsync(Client api, string code)
    {
        var r = await api.Get($"/accounts/ByCode/{code}");
        return r.Status == 200 ? r.Data : null;
    }

    [Fact]
    public async Task System_group_accounts_are_never_deleted_even_when_empty()
    {
        var api = await NewTenantAsync();
        foreach (var code in new[] { "112", "211", "111", "110", "12" })
        {
            var account = await ByCodeAsync(api, code);
            Assert.NotNull(account);
            var r = await api.Delete($"/accounts/{account!["id"].S()}");
            Assert.Equal(409, r.Status);
            Assert.NotNull(await ByCodeAsync(api, code));
        }
    }

    [Fact]
    public async Task Deleting_the_last_customer_account_keeps_the_customers_group()
    {
        // سيناريو المستخدم: حساب فرعي تحت العملاء ثم حذفه، فيبقى «العملاء» بلا فروع ولا يُحذف
        var api = await NewTenantAsync();
        var created = await api.Post("/accounts", new { code = "112901", nameAr = "عميل تجربة", nameEn = "Test customer", type = "asset", parentCode = "112", isDebitNature = true, isGroup = false });
        Assert.Equal(201, created.Status);
        Assert.Equal(200, (await api.Delete($"/accounts/{created.Data!["id"].S()}")).Status);
        Assert.Null(await ByCodeAsync(api, "112901"));

        var customers = await ByCodeAsync(api, "112");
        Assert.True(customers!["isGroup"]!.GetValue<bool>());
        Assert.Equal(409, (await api.Delete($"/accounts/{customers["id"].S()}")).Status);
        Assert.NotNull(await ByCodeAsync(api, "112"));
    }

    [Fact]
    public async Task Generated_posting_accounts_are_not_deleted_either()
    {
        // الحسابات المولَّدة آلياً (الصندوق الرئيسي، البنك الافتراضي، الإيراد، فرق السعر...) لا تُحذف ولو كانت فرعية بلا قيود
        var api = await NewTenantAsync();
        await WithDbAsync(api.TenantId, async db => { await DefaultAccounts.EnsureAsync(db, CancellationToken.None, DefaultAccounts.PurchasePriceVariance); return true; });
        foreach (var code in new[] { DefaultAccounts.Cash, DefaultAccounts.DefaultBank, DefaultAccounts.Revenue, DefaultAccounts.PurchasePriceVariance })
        {
            var account = await ByCodeAsync(api, code);
            if (account == null) continue;
            Assert.True(account["isSystem"]!.GetValue<bool>());
            Assert.Equal(409, (await api.Delete($"/accounts/{account["id"].S()}")).Status);
            Assert.NotNull(await ByCodeAsync(api, code));
        }
    }

    [Fact]
    public async Task A_category_directly_under_fixed_assets_gets_its_depreciation_accounts()
    {
        var api = await NewTenantAsync();
        var r = await api.Post("/accounts", new { code = "1201", nameAr = "سيارات", nameEn = "Cars", type = "asset", parentCode = "12", isDebitNature = true, isGroup = false });
        Assert.Equal(201, r.Status);
        var id = r.Data!["id"].G();
        var pair = await WithDbAsync(api.TenantId, db => db.Set<Account>().AsNoTracking()
            .Where(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount && a.LinkedEntityId == id).ToListAsync());
        Assert.Equal(2, pair.Count);
        Assert.Contains(pair, a => a.ParentCode == "22" && a.Type == AccountCategory.Liability && a.NameAr == "سيارات");
        Assert.Contains(pair, a => a.ParentCode == "54" && a.Type == AccountCategory.Expense && a.NameAr == "سيارات");
    }

    [Fact]
    public async Task A_group_category_under_fixed_assets_mirrors_its_branches()
    {
        var api = await NewTenantAsync();
        var group = await api.Post("/accounts", new { code = "1202", nameAr = "السيارات", nameEn = "Vehicles", type = "asset", parentCode = "12", isDebitNature = true, isGroup = true });
        Assert.Equal(201, group.Status);
        var car = await api.Post("/accounts", new { code = "120201", nameAr = "سيارة 1", nameEn = "Car 1", type = "asset", parentCode = "1202", isDebitNature = true, isGroup = false });
        Assert.Equal(201, car.Status);

        var (groupId, carId) = (group.Data!["id"].G(), car.Data!["id"].G());
        var linked = await WithDbAsync(api.TenantId, db => db.Set<Account>().AsNoTracking()
            .Where(a => a.LinkedEntityType == LinkedEntityType.FixedAssetAccount && (a.LinkedEntityId == groupId || a.LinkedEntityId == carId)).ToListAsync());
        var groupAccumulated = linked.Single(a => a.LinkedEntityId == groupId && a.Type == AccountCategory.Liability);
        Assert.True(groupAccumulated.IsGroup);
        Assert.Contains(linked, a => a.LinkedEntityId == carId && a.ParentCode == groupAccumulated.Code);
    }

    [Fact]
    public async Task Accounts_under_accumulated_depreciation_are_not_categories()
    {
        var api = await NewTenantAsync();
        Assert.Equal(201, (await api.Post("/accounts", new { code = "1201", nameAr = "سيارات", nameEn = "Cars", type = "asset", parentCode = "12", isDebitNature = true, isGroup = false })).Status);
        var r = await api.Post("/accounts", new { code = "22900", nameAr = "مجمع يدوي", nameEn = "Manual", type = "liability", parentCode = "22", isDebitNature = false, isGroup = false });
        Assert.Equal(201, r.Status);
        var id = r.Data!["id"].G();
        Assert.Equal(0, await WithDbAsync(api.TenantId, db => db.Set<Account>().CountAsync(a => a.LinkedEntityId == id)));
    }
}
