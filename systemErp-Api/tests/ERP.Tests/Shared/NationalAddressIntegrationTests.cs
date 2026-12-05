using ERP.Core.Contracts.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// تكامل العنوان الوطني المركزي (المرحلة 3) ببديل سبل: الإتاحة (التشغيل، الموافقة، تفعيل المنشأة)، والتحقق الصحيح وغير الصحيح، والتخزين
/// المؤقت، واحتساب الاستهلاك لكل منشأة وعزله، والحد الشهري، وانقطاع سبل دون تعطيل الفواتير، والقاطع، وحالة العنوان وأدلة التحقق.
/// كل اختبار بمضيف مستقل (بوابة وتخزين مؤقت خاصان به).
/// </summary>
[Collection("api")]
public class NationalAddressIntegrationTests : TestBase
{
    public NationalAddressIntegrationTests(ErpFactory f) : base(f) { }

    private static void Is(int expected, Res r, string what) => Assert.True(r.Status == expected, $"{what}: {r.Status} {r.Body?.ToJsonString()}");

    private sealed record Setup(WebApplicationFactory<Program> Host, Client Root, FakeNationalAddressProvider Spl);

    private async Task<Setup> HostAsync(int breakerFailures = 5)
    {
        var admin = await NewTenantAsync("مدير المنصة — العنوان الوطني");
        var spl = new FakeNationalAddressProvider();
        var host = Factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Platform:AdminEmails:0", admin.Email);
            b.UseSetting("NationalAddress:Spl:ApiKey", "test-key-not-real");
            b.UseSetting("NationalAddress:Spl:MaxPerMinute", "0");
            b.UseSetting("NationalAddress:Spl:MaxPerWeek", "0");
            b.UseSetting("NationalAddress:BreakerFailures", breakerFailures.ToString());
            b.ConfigureTestServices(s => s.AddSingleton<INationalAddressProvider>(spl));
        });
        var root = await admin.LoginAsAsync(host.CreateClient(), admin.Email, "Passw0rd!");
        return new Setup(host, root, spl);
    }

    private static Task<Res> Platform(Client root, bool enabled = true, bool approved = true, int quota = 100, string? reference = "SPL-2026-001")
        => root.Put("/platform/national-address/settings", new
        {
            enabled, commercialApprovalConfirmed = approved, approvalReference = reference, approvalDate = DateTime.UtcNow.Date,
            defaultMonthlyQuota = quota, alertThresholdPercent = 80,
        });

    private static async Task<Client> TenantAsync(Setup s, string name, bool enable = true)
    {
        var api = await new Client(s.Host.CreateClient()).RegisterAsync(name);
        if (enable) Is(200, await api.Put("/national-address/settings", new { enabled = true }), "enable " + name);
        return api;
    }

    private static object Known(string building = FakeNationalAddressProvider.Building)
        => new { buildingNo = building, postalCode = FakeNationalAddressProvider.Postal, additionalNo = FakeNationalAddressProvider.Additional };

    [Fact]
    public async Task Service_reaches_tenants_only_when_enabled_approved_and_opted_in()
    {
        var s = await HostAsync();
        Is(200, await Platform(s.Root, enabled: false, approved: false, reference: null), "platform off");
        var api = await TenantAsync(s, "منشأة العنوان", enable: false);

        Assert.Equal("platform_disabled", (await api.Get("/national-address/status")).Data!["reason"].S());
        Is(200, await Platform(s.Root, enabled: true, approved: false, reference: null), "platform on, not approved");
        Assert.Equal("awaiting_approval", (await api.Get("/national-address/status")).Data!["reason"].S());
        // الموافقة بلا مرجعها الكتابي مرفوضة
        Is(400, await Platform(s.Root, approved: true, reference: null), "approval without reference");
        Is(200, await Platform(s.Root), "approved");
        Assert.Equal("tenant_disabled", (await api.Get("/national-address/status")).Data!["reason"].S());

        var disabled = await api.Post("/national-address/verify", Known());
        Is(200, disabled, "verify while disabled");
        Assert.Equal("disabled", disabled.Data!["status"].S());
        Assert.Equal(0, s.Spl.Calls);

        Is(200, await api.Put("/national-address/settings", new { enabled = true }), "tenant opts in");
        var status = (await api.Get("/national-address/status")).Data!;
        Assert.True(status["available"]!.GetValue<bool>());
        Assert.False(status["shortAddressLookupSupported"]!.GetValue<bool>());

        // غير مدير المنصة لا يصل للوحة
        Is(403, await api.Get("/platform/national-address/overview"), "tenant on platform dashboard");
        // البحث بالعنوان المختصر بلا توصيف منشور: لا اتصال
        var shortLookup = await api.Get("/national-address/short-address/RRRD2929");
        Assert.Equal("not_supported", shortLookup.Data!["status"].S());
        Assert.Equal(0, s.Spl.Calls);
    }

    [Fact]
    public async Task Valid_and_invalid_addresses_are_cached_and_counted_per_tenant_in_isolation()
    {
        var s = await HostAsync();
        Is(200, await Platform(s.Root), "platform");
        var a = await TenantAsync(s, "المنشأة أ");
        var b = await TenantAsync(s, "المنشأة ب");

        var ok = (await a.Post("/national-address/verify", Known())).Data!;
        Assert.Equal("ok", ok["status"].S());
        Assert.True(ok["found"]!.GetValue<bool>());
        var bad = (await a.Post("/national-address/verify", Known("9999"))).Data!;
        Assert.Equal("not_found", bad["status"].S());
        Assert.False(bad["found"]!.GetValue<bool>());
        Is(400, await a.Post("/national-address/verify", new { buildingNo = "12", postalCode = "1", additionalNo = "" }), "bad format");

        // من التخزين المؤقت (حتى لمنشأة أخرى): لا طلب جديد ولا احتساب من الحد
        var cached = (await b.Post("/national-address/verify", Known())).Data!;
        Assert.True(cached["fromCache"]!.GetValue<bool>());
        Assert.Equal(2, s.Spl.Calls);

        Assert.Equal(2, (await a.Get("/national-address/status")).Data!["usedThisMonth"]!.GetValue<int>());
        Assert.Equal(0, (await b.Get("/national-address/status")).Data!["usedThisMonth"]!.GetValue<int>());

        var rows = (await s.Root.Get("/platform/national-address/tenants")).Data!.AsArray();
        var rowA = rows.First(r => r!["tenantId"].G() == a.TenantId)!;
        var rowB = rows.First(r => r!["tenantId"].G() == b.TenantId)!;
        Assert.Equal(2, rowA["usedThisMonth"]!.GetValue<int>());
        Assert.Equal(0, rowB["usedThisMonth"]!.GetValue<int>());
        Assert.Equal(1, rowB["cacheHitsThisMonth"]!.GetValue<int>());
        var overview = (await s.Root.Get("/platform/national-address/overview")).Data!;
        Assert.True(overview["configured"]!.GetValue<bool>());
        Assert.DoesNotContain("test-key-not-real", overview.ToJsonString()); // المفتاح لا يخرج أبداً
    }

    [Fact]
    public async Task Monthly_quota_stops_requests_without_calling_spl()
    {
        var s = await HostAsync();
        Is(200, await Platform(s.Root), "platform");
        var api = await TenantAsync(s, "منشأة بحد");
        Is(200, await s.Root.Put($"/platform/national-address/tenants/{api.TenantId}", new { monthlyQuota = 1, suspended = false }), "quota 1");

        Assert.Equal("ok", (await api.Post("/national-address/verify", Known())).Data!["status"].S());
        var over = (await api.Post("/national-address/verify", Known("4321"))).Data!;
        Assert.Equal("quota_exceeded", over["status"].S());
        Assert.Equal(1, s.Spl.Calls);
        var status = (await api.Get("/national-address/status")).Data!;
        Assert.False(status["available"]!.GetValue<bool>());
        var row = (await s.Root.Get("/platform/national-address/tenants")).Data!.AsArray().First(r => r!["tenantId"].G() == api.TenantId)!;
        Assert.Equal("reached", row["alert"].S());
        Assert.Equal(1, row["rejectedThisMonth"]!.GetValue<int>());

        // الإيقاف من المنصة
        Is(200, await s.Root.Put($"/platform/national-address/tenants/{api.TenantId}", new { monthlyQuota = (int?)null, suspended = true }), "suspend");
        Assert.Equal("suspended", (await api.Get("/national-address/status")).Data!["reason"].S());
    }

    [Fact]
    public async Task Spl_outage_never_blocks_invoices_and_opens_the_breaker()
    {
        var s = await HostAsync(breakerFailures: 2);
        Is(200, await Platform(s.Root), "platform");
        var api = await TenantAsync(s, "منشأة الانقطاع");
        s.Spl.Fail = true;

        Assert.Equal("unavailable", (await api.Post("/national-address/verify", Known("1111"))).Data!["status"].S());
        Assert.Equal("unavailable", (await api.Post("/national-address/search", new { city = "الرياض" })).Data!["status"].S());
        Assert.Equal(2, s.Spl.Calls);
        // القاطع مفتوح: لا إرسال
        Assert.Equal("unavailable", (await api.Post("/national-address/verify", Known("2222"))).Data!["status"].S());
        Assert.Equal(2, s.Spl.Calls);
        Assert.True((await s.Root.Get("/platform/national-address/overview")).Data!["breakerOpen"]!.GetValue<bool>());

        // الفاتورة بعنوان توصيل تُحفظ رغم الانقطاع، وعنوانها «غير محقق»
        var (customer, _) = await SeedCustomerAsync(api);
        var product = await SeedProductAsync(api, stock: 10);
        var sale = await api.Post("/sales-invoices", new
        {
            kind = "sales", invoiceType = "simplified", paymentMethod = "credit", partyId = customer, status = "posted", requiresShipping = true,
            deliveryCity = "الرياض", deliveryStreet = "التحلية", deliveryBuildingNo = "1111", deliveryPostalCode = "12345", deliveryAdditionalNo = "5678",
            items = new object[] { new { itemId = product, quantity = 1, unitPrice = 100, vatRate = 15 } },
        });
        Is(201, sale, "invoice during outage");
        Assert.Equal("unverified", sale.Data!["deliveryVerificationStatus"].S());
    }

    [Fact]
    public async Task Verified_addresses_mark_saved_addresses_and_invoices_and_search_fills_with_spl_source()
    {
        var s = await HostAsync();
        Is(200, await Platform(s.Root), "platform");
        var api = await TenantAsync(s, "منشأة التحقق");
        var (customer, _) = await SeedCustomerAsync(api);
        var path = $"/customers/{customer}/delivery-locations";

        // عنوان محفوظ يُتحقق منه بزر التحقق
        var wrong = (await api.Post(path, new
        {
            name = "خاطئ", city = "الرياض", street = "س", buildingNo = "9999", postalCode = "12345", additionalNo = "5678", isActive = true,
        })).Data!["id"].S();
        var check = (await api.Post($"{path}/{wrong}/verify")).Data!;
        Assert.Equal("not_found", check["verificationStatus"].S());
        Assert.False(string.IsNullOrEmpty(check["verifiedAt"].S()));

        // البحث يعيد العنوان، والحفظ بحقوله نفسها «محقق» ومصدره «سبل» دون طلب جديد
        var found = (await api.Post("/national-address/search", new { buildingNo = "1234", postalCode = "12345" })).Data!;
        Assert.Equal("ok", found["status"].S());
        var addr = found["addresses"]![0]!;
        Assert.Equal(24.7136m, addr["latitude"].D());
        var calls = s.Spl.Calls;
        var saved = (await api.Post(path, new
        {
            name = "من سبل", city = addr["city"].S(), district = addr["district"].S(), street = addr["street"].S(),
            buildingNo = addr["buildingNo"].S(), postalCode = addr["postalCode"].S(), additionalNo = addr["additionalNo"].S(),
            latitude = addr["latitude"].D(), longitude = addr["longitude"].D(), isActive = true, source = "manual",
        })).Data!;
        Assert.Equal("verified", saved["verificationStatus"].S());
        Assert.Equal("spl", saved["source"].S());
        Assert.Equal(calls, s.Spl.Calls);

        // فاتورة بعنوان توصيل بالأرقام نفسها: «محقق» دون طلب جديد
        var product = await SeedProductAsync(api, stock: 10);
        var sale = await api.Post("/sales-invoices", new
        {
            kind = "sales", invoiceType = "simplified", paymentMethod = "credit", partyId = customer, status = "posted", requiresShipping = true,
            deliveryCity = "الرياض", deliveryBuildingNo = "1234", deliveryPostalCode = "12345", deliveryAdditionalNo = "5678",
            items = new object[] { new { itemId = product, quantity = 1, unitPrice = 100, vatRate = 15 } },
        });
        Is(201, sale, "invoice");
        Assert.Equal("verified", sale.Data!["deliveryVerificationStatus"].S());
        Assert.Equal(calls, s.Spl.Calls);

        // تعديل حقل وطني يسقط التحقق
        var edited = (await api.Put($"{path}/{saved["id"].S()}", new
        {
            name = "من سبل", city = "الرياض", street = "آخر", buildingNo = "1234", postalCode = "12345", additionalNo = "5679", isActive = true,
        })).Data!;
        Assert.Equal("unverified", edited["verificationStatus"].S());
        Assert.Equal("manual", edited["source"].S());
    }
}
