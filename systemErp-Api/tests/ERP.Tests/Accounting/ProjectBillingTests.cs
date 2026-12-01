using System.Text.Json.Nodes;
using ERP.Core.Contracts.Shared;
using ERP.Core.Models.Shared;
using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>
/// المشاريع المحاسبية — الفوترة والقيود عبر الواجهة البرمجية: دفعة مقدمة تُفوتر، ومستخلص باسترداد 20% (قبل الضريبة) ومحتجز 10%
/// يُعتمد ويُفوتر، ثم الإفراج عن المحتجز؛ والدورة المختصرة حين لا تلزم مراجعة ولا اعتماد؛ والوحدة تتطلب النظام المحاسبي.
/// بند واحد: 100 متر × 100 = 10,000 بضريبة 15%.
/// </summary>
[Collection("api")]
public class ProjectBillingTests : TestBase
{
    public ProjectBillingTests(ErpFactory f) : base(f) { }

    private static void Ok(Res r, string step) => Assert.True(r.Status is 200 or 201, $"{step}: {r.Status} {r.Body?.ToJsonString()}");
    private static decimal M(JsonNode? n) => n!.GetValue<decimal>();

    private sealed record Setup(Client Api, string ProjectId, string ItemId);

    private async Task<Setup> ActiveProjectAsync(Action<JsonNode>? configure = null)
    {
        var api = await NewTenantWithModulesAsync("accounting", "projects");
        var (customer, _) = await SeedCustomerAsync(api, name: "عميل مشروع");
        var created = await api.Post("/projects", new { name = "مشروع اختبار", customerId = customer, contractValue = 10000m, currencyCode = "SAR" });
        Ok(created, "project");
        var id = created.Data!["id"].S();
        Ok(await api.Post($"/projects/{id}/status", new { status = "active" }), "activate");
        var items = await api.Put($"/projects/{id}/items", new[]
        {
            new { lineNumber = 1, description = "أعمال خرسانة", unit = "م", measurementMethod = "quantity", contractQuantity = 100m, unitPrice = 100m,
                contractAmount = 0m, vatRate = 15m, vatCategory = "standard", sortOrder = 1, isActive = true },
        });
        Ok(items, "items");
        if (configure != null)
        {
            var settings = (await api.Get($"/projects/{id}/financial-settings")).Data!;
            configure(settings);
            Ok(await api.Put($"/projects/{id}/financial-settings", settings), "settings");
        }
        return new Setup(api, id, items.Data!.AsArray()[0]!["id"].S());
    }

    private static void EnableRule(JsonNode settings, string type, decimal rate)
    {
        var rule = settings["deductionRules"]!.AsArray().First(r => r!["type"].S() == type)!;
        rule["isEnabled"] = true; rule["calculationMode"] = "percent"; rule["rate"] = rate; rule["calculationBasis"] = "current_work";
    }

    private static async Task<decimal> BalanceOfAsync(Client api, string accountId)
    {
        var code = (await api.Get($"/accounts/{accountId}")).Data!["code"].S();
        return Math.Abs((await api.Get($"/accounts/ByCode/{code}")).Data!["balance"].D());
    }

    private static Task<Res> CertificateAsync(Setup s, decimal quantity)
        => s.Api.Post($"/projects/{s.ProjectId}/certificates", new
        {
            certificateDate = DateTime.Today, items = new[] { new { projectItemId = s.ItemId, currentQuantity = quantity } }, manualDeductions = Array.Empty<object>(),
        });

    [Fact]
    public async Task Advance_certificate_recovery_retention_and_release_post_to_project_accounts()
    {
        var s = await ActiveProjectAsync(settings =>
        {
            EnableRule(settings, "advance_recovery", 20m);
            EnableRule(settings, "performance_retention", 10m);
        });
        var api = s.Api;
        var settings = (await api.Get($"/projects/{s.ProjectId}/financial-settings")).Data!;

        // الدفعة المقدمة: مسودة ثم فاتورة 1,000 + 150
        var advance = await api.Post($"/projects/{s.ProjectId}/advances", new { advanceDate = DateTime.Today, amountBeforeVat = 1000m });
        Ok(advance, "advance");
        Assert.Equal("draft", advance.Data!["status"].S());
        var invoicedAdvance = await api.Post($"/projects/{s.ProjectId}/advances/{advance.Data["id"].S()}/invoice", new { });
        Ok(invoicedAdvance, "invoice advance");
        Assert.Equal("invoiced", invoicedAdvance.Data!["status"].S());
        Assert.Equal(1150m, M(invoicedAdvance.Data["totalAmount"]));
        Assert.False(string.IsNullOrEmpty(invoicedAdvance.Data["invoiceNumber"].S()));
        Assert.Equal(1000m, await BalanceOfAsync(api, settings["advanceAccountId"].S()));

        // المستخلص: 30 متر = 3,000؛ استرداد 600 قبل الضريبة → خاضع 2,400 وضريبة 360؛ محتجز 300 من الإجمالي → صافٍ 2,460
        var cert = await CertificateAsync(s, 30m);
        Ok(cert, "certificate");
        var c = cert.Data!;
        Assert.Equal(3000m, M(c["currentWorkValue"]));
        Assert.Equal(600m, M(c["advanceRecovery"]));
        Assert.Equal(2400m, M(c["taxableAmount"]));
        Assert.Equal(360m, M(c["vatAmount"]));
        Assert.Equal(2760m, M(c["totalWithVat"]));
        Assert.Equal(300m, M(c["totalDeductions"]));
        Assert.Equal(2460m, M(c["netPayable"]));

        var certId = c["id"].S();
        foreach (var step in new[] { "submit", "review", "approve" })
            Ok(await api.Post($"/projects/{s.ProjectId}/certificates/{certId}/{step}"), step);
        var invoiced = await api.Post($"/projects/{s.ProjectId}/certificates/{certId}/invoice", new { });
        Ok(invoiced, "invoice certificate");
        Assert.Equal("invoiced", invoiced.Data!["status"].S());
        Assert.False(string.IsNullOrEmpty(invoiced.Data["invoiceNumber"].S()));

        // فاتورتان على المشروع، والمسترد 690 شامل الضريبة (600 + 90) من الدفعة
        var invoices = (await api.Get($"/projects/{s.ProjectId}/invoices")).Data!.AsArray();
        Assert.Equal(2, invoices.Count);
        Assert.Contains(invoices, i => M(i!["grandTotal"]) == 2760m);
        var advances = (await api.Get($"/projects/{s.ProjectId}/advances")).Data!.AsArray();
        Assert.Equal(460m, M(advances[0]!["remainingBalance"]));

        // الإيراد = 2,400 فاتورة + 600 استرداد؛ الدفعات المقدمة 1,000 − 600؛ المحتجز 300
        Assert.Equal(3000m, await BalanceOfAsync(api, settings["revenueAccountId"].S()));
        Assert.Equal(400m, await BalanceOfAsync(api, settings["advanceAccountId"].S()));
        var project = (await api.Get($"/projects/{s.ProjectId}")).Data!;
        Assert.Equal(300m, M(project["retentionBalance"]));
        Assert.Equal(460m, M(project["advanceBalance"]));

        // المستخلص المفوتر لا يُفوتر مرتين
        Assert.Equal(409, (await api.Post($"/projects/{s.ProjectId}/certificates/{certId}/invoice", new { })).Status);

        // الإفراج: أكثر من الرصيد يُرفض، ثم الرصيد كله
        Assert.Equal(400, (await api.Post($"/projects/{s.ProjectId}/retention-settlements", new { amount = 301m })).Status);
        var release = await api.Post($"/projects/{s.ProjectId}/retention-settlements", new { notes = "الاستلام النهائي" });
        Ok(release, "release retention");
        Assert.Equal(300m, M(release.Data!["amount"]));
        Assert.Equal(0m, M((await api.Get($"/projects/{s.ProjectId}")).Data!["retentionBalance"]));
        var retentionAccount = settings["deductionRules"]!.AsArray().First(r => r!["type"].S() == "performance_retention")!["accountId"].S();
        Assert.Equal(0m, await BalanceOfAsync(api, retentionAccount));
    }

    [Fact]
    public async Task Certificate_without_review_or_approval_is_approved_on_submit()
    {
        var s = await ActiveProjectAsync(settings =>
        {
            settings["requireCertificateReview"] = false;
            settings["requireCertificateApproval"] = false;
        });
        var cert = await CertificateAsync(s, 10m);
        Ok(cert, "certificate");
        var certId = cert.Data!["id"].S();
        Assert.False(cert.Data["requiresReview"]!.GetValue<bool>());
        var submitted = await s.Api.Post($"/projects/{s.ProjectId}/certificates/{certId}/submit");
        Ok(submitted, "submit");
        Assert.Equal("approved", submitted.Data!["status"].S());
        Assert.Equal(409, (await s.Api.Post($"/projects/{s.ProjectId}/certificates/{certId}/review")).Status);
        Ok(await s.Api.Post($"/projects/{s.ProjectId}/certificates/{certId}/invoice", new { }), "invoice");
    }

    [Fact]
    public async Task Draft_advance_cancels_and_invoiced_advance_does_not()
    {
        var s = await ActiveProjectAsync();
        var a = await s.Api.Post($"/projects/{s.ProjectId}/advances", new { advanceDate = DateTime.Today, amountBeforeVat = 500m });
        Ok(a, "advance");
        var cancelled = await s.Api.Post($"/projects/{s.ProjectId}/advances/{a.Data!["id"].S()}/cancel");
        Ok(cancelled, "cancel");
        Assert.Equal("cancelled", cancelled.Data!["status"].S());
        Assert.Equal(409, (await s.Api.Post($"/projects/{s.ProjectId}/advances/{a.Data["id"].S()}/invoice", new { })).Status);
    }

    [Fact]
    public void Projects_module_requires_accounting()
    {
        Assert.Throws<ValidationFailedException>(() => PlatformModules.Normalize(new[] { PlatformModules.Projects }));
        Assert.Equal(new[] { PlatformModules.Accounting, PlatformModules.Projects },
            PlatformModules.Normalize(new[] { PlatformModules.Projects, PlatformModules.Accounting }).Where(m => m is PlatformModules.Accounting or PlatformModules.Projects));
    }
}
