using ERP.Core.Models.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;
using ERP.Service.Services.Shared;
using ERP.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Tests;

/// <summary>
/// AccountId مرجع العمليات المحاسبية (docs/accountid-migration، المرحلة 4ب): مسارات المستندات الرئيسية تمرّر معرّف الحساب من مصدره
/// (المستند، الطرف، الإعدادات، الموقع، طريقة الدفع، ربط حساب النظام) لكل سطر قيد، فلا يصل المحرك سطر بالرمز وحده.
/// </summary>
[Collection("api")]
public class AccountIdPostingTests : TestBase
{
    public AccountIdPostingTests(ErpFactory f) : base(f) { }

    /// <summary>القيد اليدوي بالمعرّف: يكفي المعرّف (الرمز يُكمَّل)، والمعرّف مع رمز حساب آخر يُرفض ولا يُرحَّل.</summary>
    [Fact]
    public async Task Manual_journal_lines_post_by_account_id_and_reject_a_conflicting_code()
    {
        var api = await NewTenantAsync();
        var cash = (await api.Get("/accounts/ByCode/1111")).Data!["id"].S();
        var capital = (await api.Get("/accounts/ByCode/31")).Data!["id"].S();

        var ok = await api.Post("/journalentries", new { description = "بالمعرّف", lines = new[]
        {
            new { accountCode = "", accountId = cash, debit = 40m, credit = 0m },
            new { accountCode = "", accountId = capital, debit = 0m, credit = 40m },
        } });
        Assert.Equal(200, ok.Status);
        var lines = ok.Data!["lines"]!.AsArray();
        Assert.Contains(lines, l => l!["accountCode"].S() == "1111" && l["accountId"].S() == cash);
        Assert.Empty(PostingDiagnostics.CodeOnlyLines(api.TenantId));
        Assert.Equal(40m, (await api.Get("/accounts/ByCode/1111")).Data!["balance"].D());

        var conflict = await api.Post("/journalentries", new { description = "تعارض", lines = new[]
        {
            new { accountCode = "31", accountId = cash, debit = 10m, credit = 0m },
            new { accountCode = "", accountId = capital, debit = 0m, credit = 10m },
        } });
        Assert.Equal(409, conflict.Status);
        Assert.Equal(40m, (await api.Get("/accounts/ByCode/1111")).Data!["balance"].D());
    }

    [Fact]
    public async Task Invoices_returns_and_vouchers_post_every_line_by_account_id()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api, stock: 10, cost: 40);
        var (customer, customerAccount) = await SeedCustomerAsync(api);
        var (supplier, supplierAccount) = await SeedSupplierAsync(api);

        // بيع نقدي، بيع آجل، تعديله، مرتجعه، شراء آجل، سند قبض وسند صرف
        var cash = (await api.PostInvoice(new { kind = "sales", invoiceType = "simplified", paymentMethod = "cash",
            items = new[] { new { itemId = product, quantity = 1, unitPrice = 100, vatRate = 15 } } }));
        Assert.True(cash.Status == 201, cash.Body?.ToJsonString());
        var credit = await api.PostInvoice(new { kind = "sales", invoiceType = "simplified", paymentMethod = "credit", partyId = customer,
            items = new[] { new { itemId = product, quantity = 2, unitPrice = 100, vatRate = 15 } } });
        Assert.True(credit.Status == 201, credit.Body?.ToJsonString());
        var creditId = credit.Data!["id"].S();
        Assert.True((await api.PostReturn(new { originalInvoiceId = creditId, returnReason = "تالف",
            lines = new[] { new { itemId = product, quantity = 1 } } })).Status is 200 or 201);
        Assert.Equal(201, (await api.PostInvoice(new { kind = "purchase", invoiceType = "tax_invoice", paymentMethod = "credit", partyId = supplier,
            items = new[] { new { itemId = product, quantity = 4, unitPrice = 50, vatRate = 15 } } })).Status);
        Assert.True((await api.Post("/vouchers", new { type = "receipt", amount = 50m, partyName = "عميل", partyAccountCode = customerAccount,
            treasuryAccountCode = "1111", paymentMethod = "cash" })).Status is 200 or 201);
        Assert.True((await api.Post("/vouchers", new { type = "payment", amount = 30m, partyName = "مورد", partyAccountCode = supplierAccount,
            treasuryAccountCode = "1111", paymentMethod = "cash" })).Status is 200 or 201);

        Assert.Empty(PostingDiagnostics.CodeOnlyLines(api.TenantId));

        // وكل سطر محفوظ يحمل معرّف حسابه، والقيود متوازنة
        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(api.TenantId);
        var lines = await scope.ServiceProvider.GetRequiredService<ErpDbContext>().Set<JournalEntryLine>().AsNoTracking().ToListAsync();
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.NotNull(l.AccountId));
        var (d, c) = Totals(await api.Get("/reports/TrialBalance"));
        Assert.Equal(d, c);
    }

    /// <summary>
    /// مسارات المخزون والأرصدة الافتتاحية (المرحلة 4ب): التحويل بين موقعين بحسابيهما، الصرف والاستلام المخزني وإلغاء الصرف (إعادة التقييم)،
    /// والرصيد الافتتاحي للعميل والمورد — كل سطر بمعرّف حسابه من مصدره، والقيود متوازنة، ومخزون الدفاتر يطابق قيمة الأصناف.
    /// </summary>
    [Fact]
    public async Task Inventory_transfers_vouchers_and_opening_balances_post_every_line_by_account_id()
    {
        var api = await NewTenantAsync();
        var main = (await api.Get("/warehouses")).Data!["items"]!.AsArray().Single()!["id"].G();
        var jed = await api.Post("/warehouses", new { code = "JED", nameAr = "موقع جدة", nameEn = "Jeddah", location = "جدة", status = "active" });
        Assert.True(jed.Status == 201, jed.Body?.ToJsonString());
        var item = await SeedProductAsync(api, stock: 20, cost: 40);

        var transfer = await api.Post("/stocktransfers", new { fromWarehouseId = main, toWarehouseId = jed.Data!["id"].G(), items = new[] { new { itemId = item, quantity = 5 } } });
        Assert.True(transfer.Status is 200 or 201, transfer.Body?.ToJsonString());
        var issue = await api.Post("/inventory-issues", new { post = true, lines = new[] { new { itemId = item, quantity = 3 } } });
        Assert.True(issue.Status is 200 or 201, issue.Body?.ToJsonString());
        var receipt = await api.Post("/inventory-receipts", new { post = true, lines = new[] { new { itemId = item, quantity = 4, unitPrice = 55m, discount = 0m } } });
        Assert.True(receipt.Status is 200 or 201, receipt.Body?.ToJsonString());
        var cancelled = await api.Post($"/inventory-issues/{issue.Data!["id"].S()}/cancel", new { reason = "صرف بالخطأ" });
        Assert.True(cancelled.Status is 200 or 201, cancelled.Body?.ToJsonString());

        var customer = await api.Post("/customers", new { nameAr = "عميل برصيد افتتاحي", phone = "0500000001", openingBalance = 250m });
        Assert.True(customer.Status is 200 or 201, customer.Body?.ToJsonString());
        var supplier = await api.Post("/suppliers", new { nameAr = "مورد برصيد افتتاحي", phone = "0500000002", openingBalance = 120m });
        Assert.True(supplier.Status is 200 or 201, supplier.Body?.ToJsonString());

        Assert.Empty(PostingDiagnostics.CodeOnlyLines(api.TenantId));

        using var scope = Factory.Services.CreateScope();
        ((TenantContext)scope.ServiceProvider.GetRequiredService<ERP.Core.Contracts.Shared.ITenantContext>()).SetTenant(api.TenantId);
        var lines = await scope.ServiceProvider.GetRequiredService<ErpDbContext>().Set<JournalEntryLine>().AsNoTracking().ToListAsync();
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.NotNull(l.AccountId));
        var (d, c) = Totals(await api.Get("/reports/TrialBalance"));
        Assert.Equal(d, c);
        var stock = (await api.Get("/reports/InventoryReconciliation")).Data!["rows"]!.AsArray().Single(r => r!["key"].S() == "items")!;
        Assert.True(stock["difference"].D() == 0, stock.ToJsonString());
    }
}
