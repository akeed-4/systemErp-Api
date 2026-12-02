using System.Text.Json.Nodes;
using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// حسابا فئة الأصل الثابت (FixedAssetAccounts): حساب حركة تحت الأصول الثابتة (مثل «السيارات») له حساب بالاسم نفسه تحت «مجمع الإهلاك» (الخصوم)
/// وآخر تحت «الإهلاكات» (المصروفات)، تشترك فيهما أصول الفئة، يُنشآن مرة واحدة (مع الفئة، أو مع أول أصل، أو بالنقل، أو بإنشاء الناقص)،
/// ويتبعان اسمها، ولا يخرجان من مجموعتيهما، ولا يُحذفان إلا معها بلا أثر محاسبي. الحسابات القديمة لا تُمس.
/// </summary>
[Collection("api")]
public class FixedAssetAccountsTests : TestBase
{
    public FixedAssetAccountsTests(ErpFactory f) : base(f) { }

    /// <summary>مجموعة «مجمع الإهلاك» تحت الخصوم: أول رمز حر تحت 2 في الشجرة الافتراضية (21 ← 22).</summary>
    private const string Acc = "22";
    /// <summary>مجموعة «الإهلاكات» تحت المصروفات: أول رمز حر تحت 5 لا يبدأ به رمز قائم (53 تبدأ بها 530-532 ← 54).</summary>
    private const string Exp = "54";

    private static async Task<bool> ExistsAsync(Client api, string code) => (await api.Get($"/accounts/ByCode/{code}")).Status == 200;

    private async Task<T> WithDbAsync<T>(Guid tenant, Func<ErpDbContext, Task<T>> work)
    {
        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(tenant);
        return await work(scope.ServiceProvider.GetRequiredService<ErpDbContext>());
    }

    private static async Task<Guid> CenterAsync(Client api)
    {
        var c = await api.Post("/costcenters", new { code = "MNT", nameAr = "الصيانة", nameEn = "MNT", isActive = true });
        Assert.Equal(201, c.Status);
        return c.Data!["id"].G();
    }

    /// <summary>نموذج الأصل؛ الحسابات غير المحددة لا تُرسل (معرّفات الحسابين إلزامية النوع في العقد).</summary>
    private static Dictionary<string, object?> Asset(string code, Guid center, Guid? account = null, string name = "سيارة", decimal cost = 12000,
        string? acquisition = null, Guid? accumulated = null, Guid? expense = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["assetCode"] = code, ["nameAr"] = name, ["nameEn"] = "Car", ["purchaseDate"] = "2026-01-10", ["purchaseCost"] = cost,
            ["currentBookValue"] = cost, ["depreciationRate"] = 10, ["costCenterId"] = center, ["acquisitionAccountCode"] = acquisition,
        };
        if (account != null) body["assetAccountId"] = account;
        if (accumulated != null) body["accumulatedDepreciationAccountId"] = accumulated;
        if (expense != null) body["depreciationExpenseAccountId"] = expense;
        return body;
    }

    private static async Task<Res> NewAccountAsync(Client api, string code, string nameAr, string parent, string type = "asset", bool group = false, bool debit = true)
        => await api.Post("/accounts", new { code, nameAr, nameEn = "EN " + nameAr, type, parentCode = parent, isDebitNature = debit, isGroup = group });

    private static async Task<Guid> CategoryAsync(Client api, string code, string nameAr, string parent = "12")
    {
        var r = await NewAccountAsync(api, code, nameAr, parent);
        Assert.Equal(201, r.Status);
        return r.Data!["id"].G();
    }

    private static async Task<JsonNode> AccountAsync(Client api, object id) => (await api.Get($"/accounts/{id}")).Data!;
    private static async Task<JsonNode> ByCodeAsync(Client api, string code) => (await api.Get($"/accounts/ByCode/{code}")).Data!;

    private static async Task<JsonNode> ReportAsync(Client api) => (await api.Get("/accounts/fixed-asset-accounts")).Data!;

    private static JsonNode StatusOf(JsonNode report, Guid category)
        => report["accounts"]!.AsArray().First(a => a!["assetAccountId"].G() == category)!;

    private static async Task<int> ChildCountAsync(Client api, string parentCode)
        => (await api.Get("/accounts/tree")).Data!.AsArray().SelectMany(Flatten).Count(a => a["parentCode"].S() == parentCode);

    private static IEnumerable<JsonNode> Flatten(JsonNode? node)
    {
        if (node == null) yield break;
        yield return node;
        foreach (var child in node["children"]?.AsArray() ?? new JsonArray()) foreach (var n in Flatten(child)) yield return n;
    }

    /// <summary>تعديل حساب بنموذجه الحالي بعد تغيير حقول منه (كما ترسل نافذة التعديل).</summary>
    private static async Task<Res> EditAccountAsync(Client api, object id, Action<JsonObject> change)
    {
        var body = (await AccountAsync(api, id)).AsObject();
        body.Remove("children");
        change(body);
        return await api.Put($"/accounts/{id}", body);
    }

    /// <summary>حساب قائم قبل التطوير (أُضيف للشجرة دون المرور بالخدمة): فئة بلا حسابي إهلاك، أو حساب يدوي تحت 122/523.</summary>
    private Task<Guid> LegacyAccountAsync(Client api, string code, string nameAr, string parentCode, AccountCategory type, bool debit)
        => WithDbAsync(api.TenantId, async db =>
        {
            var parent = await db.Set<Account>().FirstAsync(a => a.Code == parentCode);
            var account = new Account
            {
                Id = Guid.NewGuid(), Code = code, NameAr = nameAr, NameEn = nameAr, Type = type, ParentCode = parent.Code, ParentAccountId = parent.Id,
                Level = parent.Level + 1, IsDebitNature = debit, LinkedEntityType = LinkedEntityType.General,
            };
            parent.IsGroup = true;
            db.Add(account);
            await db.SaveChangesAsync();
            return account.Id;
        });

    /// <summary>
    /// حساب نظام قديم لم يعد يُنشأ (121 «الأصول الثابتة المادية» أو 122 «مجمع الإهلاك» تحت 12) كما بقي في منشأة قديمة عليها بياناته.
    /// </summary>
    private Task<bool> LegacyGroupAsync(Client api, string code, bool isGroup)
        => WithDbAsync(api.TenantId, async db =>
        {
            if (await db.Set<Account>().AnyAsync(a => a.Code == code)) return true;
            var parent = await db.Set<Account>().FirstAsync(a => a.Code == "12");
            var accumulated = code == "122";
            db.Add(new Account
            {
                Id = Guid.NewGuid(), Code = code, NameAr = accumulated ? "مجمع الإهلاك" : "الأصول الثابتة المادية", NameEn = code,
                Type = AccountCategory.Asset, ParentCode = parent.Code, ParentAccountId = parent.Id, Level = parent.Level + 1,
                IsDebitNature = !accumulated, IsSystem = true, IsGroup = isGroup,
            });
            await db.SaveChangesAsync();
            return true;
        });

    /// <summary>
    /// منشأة قديمة قبل تأسيس مجموعات الأصول رئيسية: 121 و122 و523 حسابات حركة (الأصل بلا فئة على 121، والإهلاك على الحسابين العامين).
    /// </summary>
    private async Task<bool> LegacyPostingDefaultsAsync(Client api)
    {
        await LegacyGroupAsync(api, "121", isGroup: false);
        await LegacyGroupAsync(api, "122", isGroup: false);
        return await WithDbAsync(api.TenantId, async db =>
        {
            foreach (var a in await db.Set<Account>().Where(a => a.Code == "523").ToListAsync())
                a.IsGroup = false;
            await db.SaveChangesAsync();
            return true;
        });
    }

    [Fact]
    public async Task The_default_chart_has_the_fixed_asset_groups_ready_for_categories()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        foreach (var code in new[] { "12", "523" })
            Assert.True((await ByCodeAsync(api, code))["isGroup"]!.GetValue<bool>());
        Assert.Equal((false, false, 0, false), (await ExistsAsync(api, "121"), await ExistsAsync(api, "122"), await ChildCountAsync(api, "523"), await ExistsAsync(api, Acc)));

        // أصل بلا فئة يُرفض (لا 121: الفئة تحت 12)، وعلى فئة معرّفة يُقبل بحسابيها
        var missing = await api.Post("/fixedassets", Asset("FA-1", center));
        Assert.Equal(400, missing.Status);
        Assert.Contains("12", missing.Body!["message"].S());
        var furniture = await CategoryAsync(api, "12101", "الأثاث");
        Assert.Equal(201, (await api.Post("/fixedassets", Asset("FA-1", center, furniture))).Status);
        Assert.Equal((1, 1), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));
    }

    [Fact]
    public async Task Creating_a_category_creates_its_two_linked_accounts_and_assets_share_them()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);

        // الطبيعة من المجموعة لا من الطلب (أُرسل دائناً)
        var created = await NewAccountAsync(api, "12101", "السيارات", "12", debit: false);
        Assert.Equal(201, created.Status);
        var cars = created.Data!["id"].G();
        Assert.True(created.Data["isDebitNature"]!.GetValue<bool>());
        Assert.True((await ByCodeAsync(api, "12"))["isGroup"]!.GetValue<bool>()); // «الأصول الثابتة» رئيسي من التأسيس

        var status = StatusOf(await ReportAsync(api), cars);
        var accumulated = await AccountAsync(api, status["accumulated"]!["id"].S());
        var expense = await AccountAsync(api, status["expense"]!["id"].S());
        Assert.Equal(("22001", Acc, "السيارات"), (accumulated["code"].S(), accumulated["parentCode"].S(), accumulated["nameAr"].S()));
        Assert.Equal(("54001", Exp, "السيارات"), (expense["code"].S(), expense["parentCode"].S(), expense["nameAr"].S()));
        Assert.False(accumulated["isDebitNature"]!.GetValue<bool>());
        Assert.Equal("liability", accumulated["type"].S()); // مجمع الإهلاك تحت الخصوم
        Assert.True(expense["isDebitNature"]!.GetValue<bool>());
        Assert.Equal("expense", expense["type"].S());
        foreach (var a in new[] { accumulated, expense })
        {
            Assert.Equal("fixed_asset_account", a["linkedEntityType"].S());
            Assert.Equal(cars, a["linkedEntityId"].G());
        }

        // مجموعة تحت 12 تُنشئ حسابيها رئيسيين (شجرة موازية)، والحساب اليدوي تحت «مجمع الإهلاك» لا يُنشئ شيئاً (وطبيعته دائنة ولو أُرسل مديناً)
        Assert.Equal(201, (await NewAccountAsync(api, "12102", "وسائل نقل", "12", group: true)).Status);
        var manual = await NewAccountAsync(api, "22900", "مجمع يدوي", Acc, type: "liability", debit: true);
        Assert.Equal(201, manual.Status);
        Assert.False(manual.Data!["isDebitNature"]!.GetValue<bool>());
        Assert.Equal((3, 2), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));

        // أصلان على الفئة يستخدمان حسابيها، ولا يُنشأ حساب جديد
        foreach (var code in new[] { "FA-1", "FA-2" })
        {
            var asset = await api.Post("/fixedassets", Asset(code, center, cars));
            Assert.Equal(201, asset.Status);
            Assert.Equal(cars, asset.Data!["assetAccountId"].G());
            Assert.Equal(accumulated["id"].S(), asset.Data["accumulatedDepreciationAccountId"].S());
            Assert.Equal(expense["id"].S(), asset.Data["depreciationExpenseAccountId"].S());
        }
        Assert.Equal((3, 2), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));
        Assert.Equal(2, StatusOf(await ReportAsync(api), cars)["assetCount"]!.GetValue<int>());

        // حساب الأصل حساب حركة تحت 121: لا الرئيسي 121، ولا مجموعة، ولا حساب خارجها
        Assert.Equal(400, (await api.Post("/fixedassets", Asset("FA-3", center))).Status);
        Assert.Equal(400, (await api.Post("/fixedassets", Asset("FA-3", center, (await ByCodeAsync(api, "12102"))["id"].G()))).Status);
        Assert.Equal(400, (await api.Post("/fixedassets", Asset("FA-3", center, (await ByCodeAsync(api, "1111"))["id"].G()))).Status);

        // الإهلاك يُرحَّل على حسابي الفئة
        Assert.Equal(200, (await api.Post("/fixedassets/depreciation/post", new { period = "2026-01" })).Status);
        Assert.Equal(200, (await api.Get("/reports/AccountStatement/22001")).Status);
        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }

    [Fact]
    public async Task A_group_category_gets_a_parallel_depreciation_tree_and_its_children_land_under_it()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);

        // «السيارات» رئيسي تحت 121: حساباه رئيسيان تحت 122 و523
        var cars = (await NewAccountAsync(api, "12101", "السيارات", "12", group: true)).Data!["id"].G();
        var carsAccumulated = await ByCodeAsync(api, "22001");
        var carsExpense = await ByCodeAsync(api, "54001");
        Assert.Equal(("السيارات", true, cars), (carsAccumulated["nameAr"].S(), carsAccumulated["isGroup"]!.GetValue<bool>(), carsAccumulated["linkedEntityId"].G()));
        Assert.Equal(("السيارات", true, cars), (carsExpense["nameAr"].S(), carsExpense["isGroup"]!.GetValue<bool>(), carsExpense["linkedEntityId"].G()));

        // فرع تحته: حساباه حركة تحت حسابي «السيارات»، والأصل عليه يستخدمهما ويُهلَك عليهما
        var car1 = await CategoryAsync(api, "1210101", "سيارة 1", "12101");
        var status = StatusOf(await ReportAsync(api), car1);
        Assert.Equal(("22001001", "54001001"), (status["accumulated"]!["code"].S(), status["expense"]!["code"].S()));
        Assert.Equal("22001", (await AccountAsync(api, status["accumulated"]!["id"].S()))["parentCode"].S());
        var asset = (await api.Post("/fixedassets", Asset("FA-1", center, car1))).Data!;
        Assert.Equal(status["accumulated"]!["id"].S(), asset["accumulatedDepreciationAccountId"].S());
        Assert.Equal(200, (await api.Post("/fixedassets/depreciation/post", new { period = "2026-01" })).Status);

        // حساب الإهلاك الرئيسي بفروعه لا يصير حركة
        Assert.Equal(409, (await EditAccountAsync(api, carsAccumulated["id"].S(), b => b["isGroup"] = false)).Status);

        // فئة حركة بلا أثر تُحوَّل إلى رئيسي: حساباها يصيران رئيسيين (بالرمز نفسه) وفروعها تحتهما، وتعود حركة بعد حذف فروعها
        var furniture = await CategoryAsync(api, "12102", "الأثاث");
        Assert.Equal(200, (await EditAccountAsync(api, furniture, b => b["isGroup"] = true)).Status);
        var furnitureAccumulated = await ByCodeAsync(api, "22002");
        Assert.True(furnitureAccumulated["isGroup"]!.GetValue<bool>());
        Assert.True((await ByCodeAsync(api, "54002"))["isGroup"]!.GetValue<bool>());
        // ويتبع فئته رئيسياً أو فرعياً: لا يُغيَّر نوعه منفرداً
        Assert.Equal(400, (await EditAccountAsync(api, furnitureAccumulated["id"].S(), b => b["isGroup"] = false)).Status);
        var desk = await CategoryAsync(api, "1210201", "مكاتب", "12102");
        Assert.Equal("22002", (await AccountAsync(api, StatusOf(await ReportAsync(api), desk)["accumulated"]!["id"].S()))["parentCode"].S());
        Assert.Equal(200, (await api.Delete($"/accounts/{desk}")).Status);
        Assert.Equal(200, (await EditAccountAsync(api, furniture, b => b["isGroup"] = false)).Status);
        Assert.False((await ByCodeAsync(api, "22002"))["isGroup"]!.GetValue<bool>());

        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }

    [Fact]
    public async Task Concurrent_assets_and_repeated_setup_never_duplicate_the_category_accounts()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);

        // منشأة قديمة بلا فئات: 121 حساب حركة يُعامل فئةً، والأصول المتزامنة تشترك في حسابين فقط
        await LegacyPostingDefaultsAsync(api);
        var results = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => api.Post("/fixedassets", Asset($"FA-{i}", center))));
        Assert.All(results, r => Assert.Equal(201, r.Status));
        Assert.Single(results.Select(r => r.Data!["accumulatedDepreciationAccountId"].S()).Distinct());
        Assert.Single(results.Select(r => r.Data!["depreciationExpenseAccountId"].S()).Distinct());
        Assert.Equal((1, 1), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));
        Assert.Equal("الأصول الثابتة المادية", (await ByCodeAsync(api, "22001"))["nameAr"].S());

        // إنشاء الناقص المتكرر والمتزامن لا يكرر شيئاً
        var setups = await Task.WhenAll(Enumerable.Range(1, 4).Select(_ => api.Post("/accounts/fixed-asset-accounts")));
        Assert.All(setups, r => Assert.Equal(200, r.Status));
        Assert.All(setups, r => Assert.Equal(0, r.Data!["createdCount"]!.GetValue<int>()));
        Assert.Equal((1, 1), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));
    }

    [Fact]
    public async Task Renaming_or_recoding_a_category_keeps_its_accounts_and_their_names_follow_it()
    {
        var api = await NewTenantAsync();
        var cars = await CategoryAsync(api, "12101", "السيارات");
        var status = StatusOf(await ReportAsync(api), cars);
        var accumulatedId = status["accumulated"]!["id"].S();
        var expenseId = status["expense"]!["id"].S();

        var renamed = await EditAccountAsync(api, cars, b => { b["nameAr"] = "المركبات"; b["nameEn"] = "Vehicles"; b["code"] = "12109"; });
        Assert.Equal(200, renamed.Status);
        var accumulated = await AccountAsync(api, accumulatedId);
        Assert.Equal(("22001", "المركبات", "Vehicles"),
            (accumulated["code"].S(), accumulated["nameAr"].S(), accumulated["nameEn"].S()));
        Assert.Equal(cars, accumulated["linkedEntityId"].G());
        Assert.Equal(("54001", "المركبات"), ((await AccountAsync(api, expenseId))["code"].S(), (await AccountAsync(api, expenseId))["nameAr"].S()));
        Assert.Equal((1, 1), (await ChildCountAsync(api, Acc), await ChildCountAsync(api, Exp)));

        // اسم الحساب المرتبط لا يُعدَّل منفرداً، وبقية حقوله تُعدَّل
        Assert.Equal(400, (await EditAccountAsync(api, accumulatedId, b => b["nameAr"] = "اسم آخر")).Status);
        Assert.Equal(200, (await EditAccountAsync(api, accumulatedId, b => b["notes"] = "ملاحظة")).Status);
        Assert.Equal("المركبات", (await AccountAsync(api, accumulatedId))["nameAr"].S());
        // ولا يخرج من مجموعته بتغيير أبيه، والفئة لا تخرج من 121
        Assert.Equal(400, (await EditAccountAsync(api, accumulatedId, b => b["parentCode"] = "12")).Status);
        Assert.Equal(400, (await EditAccountAsync(api, cars, b => b["parentCode"] = "11")).Status);
    }

    [Fact]
    public async Task Category_accounts_are_deleted_only_with_their_category_and_never_with_history()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        var cars = await CategoryAsync(api, "12101", "السيارات");
        var status = StatusOf(await ReportAsync(api), cars);
        var accumulatedId = status["accumulated"]!["id"].S();
        var expenseId = status["expense"]!["id"].S();

        // حساب مرتبط لا يُحذف منفرداً
        Assert.Equal(409, (await api.Delete($"/accounts/{accumulatedId}")).Status);

        // فئة عليها أصل لا تُحذف؛ وحذف الأصل (بلا أثر) لا يحذف حسابي الفئة
        var asset = (await api.Post("/fixedassets", Asset("FA-1", center, cars))).Data!;
        Assert.Equal(409, (await api.Delete($"/accounts/{cars}")).Status);
        Assert.Equal(200, (await api.Delete($"/fixedassets/{asset["id"].S()}")).Status);
        Assert.Equal(200, (await api.Get($"/accounts/{accumulatedId}")).Status);

        // قيد على حساب الفئة يمنع حذفها ويبقي كل شيء
        var entry = await api.Post("/journalentries", new
        {
            date = DateTime.UtcNow, description = "قيد",
            lines = new object[] { new { accountCode = "1111", debit = 5, credit = 0 }, new { accountCode = "22001", debit = 0, credit = 5 } },
        });
        Assert.Equal(200, entry.Status);
        Assert.Equal(409, (await api.Delete($"/accounts/{cars}")).Status);
        Assert.Equal(200, (await api.Get($"/accounts/{cars}")).Status);
        Assert.Equal(200, (await api.Get($"/accounts/{accumulatedId}")).Status);

        // فئة بلا أثر تُحذف مع حسابيها، والرقم المحذوف لا يُعاد
        var trucks = await CategoryAsync(api, "12102", "الشاحنات");
        var truckStatus = StatusOf(await ReportAsync(api), trucks);
        Assert.Equal("22002", truckStatus["accumulated"]!["code"].S());
        Assert.Equal(200, (await api.Delete($"/accounts/{trucks}")).Status);
        Assert.Equal(404, (await api.Get($"/accounts/{truckStatus["accumulated"]!["id"].S()}")).Status);
        Assert.Equal(404, (await api.Get($"/accounts/{truckStatus["expense"]!["id"].S()}")).Status);
        var furniture = await CategoryAsync(api, "12103", "الأثاث");
        var next = StatusOf(await ReportAsync(api), furniture);
        Assert.Equal("22003", next["accumulated"]!["code"].S());
        Assert.Equal(200, (await api.Get($"/accounts/{expenseId}")).Status);

        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }

    [Fact]
    public async Task Moving_keeps_categories_under_fixed_assets_and_depreciation_accounts_in_their_groups()
    {
        var api = await NewTenantAsync();
        var cars = await CategoryAsync(api, "12101", "السيارات");
        var transport = (await NewAccountAsync(api, "12102", "وسائل نقل", "12", group: true)).Data!["id"].G();
        var before = StatusOf(await ReportAsync(api), cars);

        // تحت فئة رئيسية أخرى داخل 121: مسموح، وحسابا الإهلاك كما هما برموزهما وربطهما
        var moved = await api.Post($"/accounts/{cars}/move", new { newParentAccountId = transport });
        Assert.Equal(200, moved.Status);
        var after = StatusOf(await ReportAsync(api), cars);
        Assert.Equal(before["accumulated"]!.ToJsonString(), after["accumulated"]!.ToJsonString());
        Assert.Equal(before["expense"]!.ToJsonString(), after["expense"]!.ToJsonString());

        // خارج 121، أو حساب إهلاك خارج مجموعته: مرفوض
        var currentAssets = (await ByCodeAsync(api, "11"))["id"].G();
        Assert.Equal(409, (await api.Post($"/accounts/{cars}/move", new { newParentAccountId = currentAssets })).Status);
        Assert.False((await api.Post($"/accounts/{cars}/move/preview", new { newParentAccountId = currentAssets })).Data!["canMove"]!.GetValue<bool>());
        Assert.Equal(409, (await api.Post($"/accounts/{after["accumulated"]!["id"].S()}/move", new { newParentAccountId = currentAssets })).Status);
        var operating = (await ByCodeAsync(api, "52"))["id"].G();
        Assert.Equal(409, (await api.Post($"/accounts/{after["expense"]!["id"].S()}/move", new { newParentAccountId = operating })).Status);

        // حساب حركة يُنقل إلى 121 يصير فئة ويُنشأ له حساباه
        var outsider = await NewAccountAsync(api, "1190", "معدات", "11");
        Assert.Equal(201, outsider.Status);
        var equipment = outsider.Data!["id"].G();
        Assert.Equal(200, (await api.Post($"/accounts/{equipment}/move", new { newParentAccountId = transport })).Status);
        var status = StatusOf(await ReportAsync(api), equipment);
        Assert.Equal("معدات", status["accumulated"]!["nameAr"].S());
        Assert.Equal("معدات", status["expense"]!["nameAr"].S());
    }

    [Fact]
    public async Task Existing_accounts_get_missing_ones_created_or_manually_linked_without_touching_balances()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        var cars = await CategoryAsync(api, "12101", "السيارات");
        // قبل التطوير: فئة بلا حسابي إهلاك، وحسابات يدوية تحت 122 و523
        var machines = await LegacyAccountAsync(api, "12105", "الآلات", "12", AccountCategory.Asset, debit: true);
        await LegacyGroupAsync(api, "122", isGroup: true); // مجمع إهلاك قديم بقي في المنشأة
        var manualAccumulated = await LegacyAccountAsync(api, "122905", "مجمع إهلاك الآلات القديم", "122", AccountCategory.Asset, debit: false);
        var otherAccumulated = await LegacyAccountAsync(api, "122906", "مجمع آخر", "122", AccountCategory.Asset, debit: false);
        var manualExpense = await LegacyAccountAsync(api, "523905", "إهلاك يدوي", "523", AccountCategory.Expense, debit: true);
        var trialBefore = Totals(await api.Get("/reports/TrialBalance"));

        var report = await ReportAsync(api);
        Assert.Equal(2, report["missingCount"]!.GetValue<int>());
        Assert.Null(StatusOf(report, machines)["accumulated"]);
        var candidates = report["candidates"]!.AsArray().Select(c => (c!["id"].G(), c["role"].S())).ToList();
        Assert.Contains((manualAccumulated, "accumulated"), candidates);
        Assert.Contains((manualExpense, "expense"), candidates);
        Assert.DoesNotContain(candidates, c => c.Item1 == StatusOf(report, cars)["accumulated"]!["id"].G()); // المرتبط ليس مرشحاً

        // ربط يدوي: الحساب يصير مرتبطاً واسمه يتبع الفئة
        var linked = await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines, accumulatedAccountId = manualAccumulated });
        Assert.Equal(200, linked.Status);
        var account = await AccountAsync(api, manualAccumulated);
        Assert.Equal(("122905", "الآلات", "fixed_asset_account"), (account["code"].S(), account["nameAr"].S(), account["linkedEntityType"].S()));
        Assert.Equal(machines, account["linkedEntityId"].G());

        // الدور مربوط مسبقاً، وتصنيف غير مناسب، وحساب رئيسي، وحساب مرتبط بفئة أخرى، وحساب تستخدمه أصول فئة أخرى: مرفوضة
        Assert.Equal(409, (await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines, accumulatedAccountId = otherAccumulated })).Status);
        Assert.Equal(400, (await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines, expenseAccountId = otherAccumulated })).Status);
        Assert.Equal(400, (await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines, expenseAccountId = (await ByCodeAsync(api, "523"))["id"].G() })).Status);
        Assert.Equal(409, (await api.Post("/accounts/fixed-asset-accounts/link",
            new { assetAccountId = machines, expenseAccountId = StatusOf(report, cars)["expense"]!["id"].G() })).Status);
        Assert.Equal(201, (await api.Post("/fixedassets", Asset("FA-1", center, cars, expense: manualExpense))).Status);
        Assert.Equal(409, (await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines, expenseAccountId = manualExpense })).Status);
        Assert.Equal(400, (await api.Post("/accounts/fixed-asset-accounts/link", new { assetAccountId = machines })).Status);

        // إنشاء الناقص: مصروف إهلاك الآلات فقط، ثم لا شيء
        var ensured = (await api.Post("/accounts/fixed-asset-accounts")).Data!;
        Assert.Equal((1, 0), (ensured["createdCount"]!.GetValue<int>(), ensured["missingCount"]!.GetValue<int>()));
        Assert.Equal("الآلات", StatusOf(ensured, machines)["expense"]!["nameAr"].S());
        Assert.Equal(manualAccumulated, StatusOf(ensured, machines)["accumulated"]!["id"].G());
        Assert.Equal(0, (await api.Post("/accounts/fixed-asset-accounts")).Data!["createdCount"]!.GetValue<int>());

        // أصل على الفئة القديمة يستخدم الحسابين المربوطين، ولا تتغير الأرصدة
        var asset = (await api.Post("/fixedassets", Asset("FA-2", center, machines))).Data!;
        Assert.Equal(manualAccumulated, asset["accumulatedDepreciationAccountId"].G());
        Assert.Equal(trialBefore, Totals(await api.Get("/reports/TrialBalance")));
    }

    [Fact]
    public async Task Assets_with_accounting_history_cannot_be_deleted_or_change_category()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        var cars = await CategoryAsync(api, "12101", "السيارات");
        var trucks = await CategoryAsync(api, "12102", "الشاحنات");

        // إهلاك مرحَّل
        var depreciated = (await api.Post("/fixedassets", Asset("FA-1", center, cars))).Data!;
        Assert.Equal(200, (await api.Post("/fixedassets/depreciation/post", new { period = "2026-01", assetIds = new[] { depreciated["id"].G() } })).Status);
        var blocked = await api.Delete($"/fixedassets/{depreciated["id"].S()}");
        Assert.Equal(409, blocked.Status);
        Assert.Contains("استبعد", blocked.Body!["message"].S());
        Assert.Equal(409, (await api.Put($"/fixedassets/{depreciated["id"].S()}", Asset("FA-1", center, trucks))).Status);

        // قيد اقتناء
        var funded = (await api.Post("/fixedassets", Asset("FA-2", center, cars, acquisition: "1111"))).Data!;
        Assert.Equal(409, (await api.Delete($"/fixedassets/{funded["id"].S()}")).Status);

        // أصل بلا أثر: تغيير فئته ينقله إلى حسابي الفئة الجديدة
        var fresh = (await api.Post("/fixedassets", Asset("FA-3", center, cars))).Data!;
        var moved = await api.Put($"/fixedassets/{fresh["id"].S()}", Asset("FA-3", center, trucks,
            accumulated: fresh["accumulatedDepreciationAccountId"].G(), expense: fresh["depreciationExpenseAccountId"].G()));
        Assert.Equal(200, moved.Status);
        var truckStatus = StatusOf(await ReportAsync(api), trucks);
        Assert.Equal(truckStatus["accumulated"]!["id"].S(), moved.Data!["accumulatedDepreciationAccountId"].S());
        Assert.Equal(truckStatus["expense"]!["id"].S(), moved.Data["depreciationExpenseAccountId"].S());

        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }

    [Fact]
    public async Task Tenants_already_posting_on_the_default_accounts_keep_using_them()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        await LegacyPostingDefaultsAsync(api);
        var shared122 = (await api.Get("/accounts/ByCode/122")).Data!["id"].S();
        var shared523 = (await api.Get("/accounts/ByCode/523")).Data!["id"].S();

        // أصل قائم على الحسابين العامين (حُدِّدا صراحةً كما قبل حسابات الفئات) وله إهلاك مرحَّل عليهما
        var legacy = await api.Post("/fixedassets", new
        {
            assetCode = "FA-1", nameAr = "أصل", nameEn = "A", purchaseDate = "2026-01-10", purchaseCost = 1200, currentBookValue = 1200,
            depreciationRate = 10, costCenterId = center, accumulatedDepreciationAccountId = shared122, depreciationExpenseAccountId = shared523,
        });
        Assert.Equal(201, legacy.Status);
        Assert.Equal(shared122, legacy.Data!["accumulatedDepreciationAccountId"].S());
        Assert.Equal(200, (await api.Post("/fixedassets/depreciation/post", new { period = "2026-01", assetIds = new[] { legacy.Data["id"].G() } })).Status);

        // 122 و523 مستخدمان مباشرة: حسابا الأصل الجديد تحت المجموعتين الجديدتين، و122/523 القديمان كما هما بلا فروع
        var fresh = (await api.Post("/fixedassets", Asset("FA-2", center))).Data!;
        Assert.Equal(("22001", "54001"), await AssetAccountsAsync(api, fresh["id"].G()));
        Assert.Equal(0, await ChildCountAsync(api, "122"));
        Assert.Equal(0, await ChildCountAsync(api, "523"));
        Assert.Equal(200, (await api.Post("/fixedassets/depreciation/post", new { period = "2026-02" })).Status); // الأصلان معاً
        var report = await ReportAsync(api);
        Assert.True(report["accumulatedParentAvailable"]!.GetValue<bool>());
        Assert.Equal(0, (await api.Post("/accounts/fixed-asset-accounts")).Data!["createdCount"]!.GetValue<int>());

        // تعديل اسم الأصل لا يعيد تسمية الحساب العام
        Assert.Equal(200, (await api.Put($"/fixedassets/{fresh["id"].S()}", Asset("FA-2", center, name: "شاحنة"))).Status);
        Assert.Equal("مجمع الإهلاك", (await api.Get("/accounts/ByCode/122")).Data!["nameAr"].S());
        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }

    [Fact]
    public async Task Legacy_per_asset_accounts_keep_following_their_asset()
    {
        var api = await NewTenantAsync();
        var center = await CenterAsync(api);
        var asset = (await api.Post("/fixedassets", Asset("FA-1", center, await CategoryAsync(api, "12101", "السيارات")))).Data!;
        var assetId = asset["id"].G();
        await LegacyGroupAsync(api, "122", isGroup: true);
        // حسابا أصل قديمان مخصصان له (النموذج السابق): يُحوَّل حسابا الأصل إليهما مباشرة في قاعدة البيانات
        var (accumulated, expense) = await WithDbAsync(api.TenantId, async db =>
        {
            var parent122 = await db.Set<Account>().FirstAsync(a => a.Code == "122");
            var parent523 = await db.Set<Account>().FirstAsync(a => a.Code == "523");
            Account Legacy(Account parent, string code, AccountCategory type, bool debit) => new()
            {
                Id = Guid.NewGuid(), Code = code, NameAr = "قديم " + code, NameEn = code, Type = type, ParentCode = parent.Code, ParentAccountId = parent.Id,
                Level = parent.Level + 1, IsDebitNature = debit, LinkedEntityType = LinkedEntityType.FixedAsset, LinkedEntityId = assetId,
            };
            var acc = Legacy(parent122, "122800", AccountCategory.Asset, false);
            var exp = Legacy(parent523, "523800", AccountCategory.Expense, true);
            db.AddRange(acc, exp);
            var row = await db.Set<FixedAsset>().FirstAsync(f => f.Id == assetId);
            row.AccumulatedDepreciationAccountId = acc.Id;
            row.DepreciationExpenseAccountId = exp.Id;
            await db.SaveChangesAsync();
            return (acc.Id, exp.Id);
        });

        Assert.Equal(200, (await api.Put($"/fixedassets/{assetId}", Asset("FA-1", center, name: "شاحنة"))).Status);
        Assert.Contains("شاحنة", (await AccountAsync(api, accumulated))["nameAr"].S());
        Assert.Equal(accumulated, (await api.Get($"/fixedassets/{assetId}")).Data!["accumulatedDepreciationAccountId"].G());
        Assert.Equal(409, (await api.Delete($"/accounts/{expense}")).Status);
        Assert.Equal(200, (await api.Delete($"/fixedassets/{assetId}")).Status);
        Assert.Equal(404, (await api.Get($"/accounts/{accumulated}")).Status);
    }
}
