using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>
/// تصحيح فاتورة المشتريات المرحّلة بعد حركات لاحقة: لا تُعكس الفاتورة كاملة (409 برسالة المستهلك والمتاح)، والبيان ورقم فاتورة المورد
/// يُحفظان دون عكس، وفرق السعر يُقسم بين المخزون وتكلفة المبيعات/فرق السعر حسب طريقة التكلفة بقيد مستقل يبقي المخزون مساوياً لقيمة أصنافه،
/// وإلغاؤه يعكسه، ونقل مراكز التكلفة وزيادة الكمية بمستندهما.
/// </summary>
[Collection("api")]
public class PurchaseInvoiceCorrectionTests : TestBase
{
    public PurchaseInvoiceCorrectionTests(ErpFactory f) : base(f) { }

    private static object Policy(string method)
        => new { method, recalculateOnNewPurchase = true, includeFreightAndCustoms = true, negativeInventoryPolicy = "prohibit", standardCostVarianceAccountCode = "513" };

    private static async Task<Guid> ProductAsync(Client api, string sku, decimal? standardCost = null)
    {
        await api.Post("/productcategories", new { code = "C1", nameAr = "تصنيف" });
        await api.Post("/unitsofmeasure", new { code = "PCS", nameAr = "قطعة", isBaseUnit = true, conversionFactor = 1 });
        var p = await api.Post("/products", new { sku, nameAr = "صنف " + sku, category = "C1", unit = "PCS", sellingPrice = 100, vatRate = 15, standardCost });
        Assert.Equal(201, p.Status);
        return p.Data!["id"].G();
    }

    private static object Invoice(Guid supplier, Guid item, decimal qty, decimal price, string? notes = null, string? reference = null)
        => new
        {
            kind = "purchase", invoiceType = "simplified", paymentMethod = "credit", partyId = supplier, notes, referenceNumber = reference,
            items = new[] { new { itemId = item, quantity = qty, unitPrice = price, vatRate = 15 } },
        };

    private static async Task<Res> PurchaseAsync(Client api, Guid supplier, Guid item, decimal qty, decimal price)
    {
        var res = await api.Post("/purchase-invoices", Invoice(supplier, item, qty, price, "توريد", "SUP-1"));
        Assert.Equal(201, res.Status);
        return res;
    }

    private static async Task SellAsync(Client api, Guid item, decimal qty)
        => Assert.Equal(201, (await api.Post("/sales-invoices", new
        {
            kind = "sales", invoiceType = "simplified", paymentMethod = "cash",
            items = new[] { new { itemId = item, quantity = qty, unitPrice = 100, vatRate = 15 } },
        })).Status);

    /// <summary>صافي كل حساب في القيد: موجب مدين، سالب دائن.</summary>
    private static async Task<Dictionary<string, decimal>> EntryAsync(Client api, string entryId)
        => (await api.Get($"/journalentries/{entryId}")).Data!["lines"]!.AsArray()
            .GroupBy(l => l!["accountCode"].S()).ToDictionary(g => g.Key, g => g.Sum(l => l!["debit"].D() - l!["credit"].D()));

    private static async Task<decimal> AverageCostAsync(Client api, Guid product) => (await api.Get($"/products/{product}")).Data!["averageCost"].D();

    private static async Task<string> LineIdAsync(Client api, string invoiceId)
        => (await api.Get($"/purchase-invoices/{invoiceId}")).Data!["items"]![0]!["id"].S();

    private static async Task<Res> PriceCorrectionAsync(Client api, string invoiceId, decimal price, bool adjustVat = true, string? note = "CN-9")
        => await api.Post("/purchase-invoice-corrections", new
        {
            originalInvoiceId = invoiceId, type = "price_adjustment", reason = "خطأ في سعر المورد", adjustVat,
            supplierNoteNumber = note, supplierNoteDate = note == null ? (DateTime?)null : DateTime.Today,
            lines = new[] { new { originalLineId = await LineIdAsync(api, invoiceId), correctedUnitPrice = price } },
        });

    private static async Task AssertBalancedAsync(Client api)
    {
        var (debit, credit) = Totals(await api.Get("/reports/TrialBalance"));
        Assert.Equal(debit, credit);
    }

    [Fact]
    public async Task Editing_a_consumed_purchase_is_refused_with_consumed_and_available_quantities()
    {
        var api = await NewTenantAsync();
        var item = await ProductAsync(api, "A");
        var (supplier, _) = await SeedSupplierAsync(api);
        var invoiceId = (await PurchaseAsync(api, supplier, item, 100, 10)).Data!["id"].S();
        await SellAsync(api, item, 2);

        var edit = await api.Put($"/purchase-invoices/{invoiceId}", Invoice(supplier, item, 100, 12, "توريد", "SUP-1"));
        Assert.Equal(409, edit.Status);
        var message = edit.Body!["message"].S();
        Assert.Contains("صنف A", message);
        Assert.Contains("98", message); // المتاح
        Assert.Contains("2", message);  // المستهلك

        // الأثر يعرض الكميات نفسها، ويمنع التعديل الكامل ويسمح بالتصحيح
        var impact = (await api.Get($"/purchase-invoice-corrections/impact/{invoiceId}")).Data!;
        Assert.True(impact["hasLaterMovements"]!.GetValue<bool>());
        Assert.False(impact["canFullEdit"]!.GetValue<bool>());
        Assert.True(impact["canCorrect"]!.GetValue<bool>());
        Assert.Equal(2, impact["lines"]![0]!["consumedQuantity"].D());
        Assert.Equal(98, impact["lines"]![0]!["availableQuantity"].D());
        await AssertBalancedAsync(api);
    }

    [Fact]
    public async Task Notes_and_supplier_invoice_number_save_without_reversing_the_invoice()
    {
        var api = await NewTenantAsync();
        var item = await ProductAsync(api, "A");
        var (supplier, _) = await SeedSupplierAsync(api);
        var purchase = await PurchaseAsync(api, supplier, item, 100, 10);
        var invoiceId = purchase.Data!["id"].S();
        await SellAsync(api, item, 2);
        var movementsBefore = (await api.Get("/inventory/movements")).Data;

        var edit = await api.Put($"/purchase-invoices/{invoiceId}", Invoice(supplier, item, 100, 10, "توريد مصحح البيان", "SUP-77"));
        Assert.Equal(200, edit.Status);
        Assert.Equal("posted", edit.Data!["status"].S());
        Assert.Equal("توريد مصحح البيان", edit.Data["notes"].S());
        Assert.Equal("SUP-77", edit.Data["referenceNumber"].S());
        Assert.Equal(purchase.Data["journalEntryId"].S(), edit.Data["journalEntryId"].S());
        Assert.Equal(movementsBefore?.ToJsonString(), (await api.Get("/inventory/movements")).Data?.ToJsonString()); // لا عكس ولا إعادة ترحيل
        Assert.Equal(10, await AverageCostAsync(api, item));
        await AssertBalancedAsync(api);
    }

    [Fact]
    public async Task Moving_average_price_increase_splits_between_inventory_and_cogs_and_cancel_mirrors_it()
    {
        var api = await NewTenantAsync();
        Assert.Equal(200, (await api.Put("/costing/policy", Policy("moving_average"))).Status);
        var item = await ProductAsync(api, "A");
        var (supplier, supplierAccount) = await SeedSupplierAsync(api);
        var invoiceId = (await PurchaseAsync(api, supplier, item, 10, 10)).Data!["id"].S();
        await SellAsync(api, item, 4);

        var created = await PriceCorrectionAsync(api, invoiceId, 12);
        Assert.Equal(201, created.Status);
        Assert.Equal("draft", created.Data!["status"].S());
        Assert.Equal(20, created.Data["netDifference"].D());
        Assert.Equal(3, created.Data["vatDifference"].D());
        Assert.Equal(10, await AverageCostAsync(api, item)); // المسودة لا تمس التكلفة
        var id = created.Data["id"].S();

        // المعاينة تطابق الترحيل ولا تحفظ شيئاً
        var preview = (await api.Get($"/purchase-invoice-corrections/{id}/journal-preview")).Data!;
        Assert.Equal(12, preview["inventoryAmount"].D());
        Assert.Equal(8, preview["expensedAmount"].D());
        Assert.Equal(10, await AverageCostAsync(api, item));

        var posted = await api.Post($"/purchase-invoice-corrections/{id}/post");
        Assert.Equal(200, posted.Status);
        Assert.Equal("posted", posted.Data!["status"].S());
        var entry = await EntryAsync(api, posted.Data["journalEntryId"].S());
        Assert.Equal(12, entry[MainSiteInventory]); // 6 باقية × 2
        Assert.Equal(8, entry["511"]);              // 4 مبيعة × 2
        Assert.Equal(3, entry["1131"]);
        Assert.Equal(-23, entry[supplierAccount]);
        Assert.Equal(12, await AverageCostAsync(api, item));
        Assert.Equal(409, (await api.Post($"/purchase-invoice-corrections/{id}/post")).Status);
        await AssertBalancedAsync(api);

        // الفاتورة عليها تصحيح: لا تُعدَّل أصنافها ولا تُحذف
        Assert.Equal(409, (await api.Put($"/purchase-invoices/{invoiceId}", Invoice(supplier, item, 10, 13))).Status);
        Assert.Equal(409, (await api.Delete($"/purchase-invoices/{invoiceId}")).Status);

        Assert.Equal(400, (await api.Post($"/purchase-invoice-corrections/{id}/cancel", new { reason = "" })).Status);
        var cancelled = await api.Post($"/purchase-invoice-corrections/{id}/cancel", new { reason = "إشعار المورد أُلغي" });
        Assert.Equal(200, cancelled.Status);
        Assert.Equal("cancelled", cancelled.Data!["status"].S());
        var reverse = await EntryAsync(api, cancelled.Data["cancelJournalEntryId"].S());
        Assert.Equal(-12, reverse[MainSiteInventory]); Assert.Equal(-8, reverse["511"]); Assert.Equal(-3, reverse["1131"]); Assert.Equal(23, reverse[supplierAccount]);
        Assert.Equal(10, await AverageCostAsync(api, item));
        await AssertBalancedAsync(api);
    }

    [Theory]
    [InlineData("last_purchase")]
    [InlineData("fifo")]
    public async Task Consumed_share_goes_to_variance_or_cogs_by_costing_method(string method)
    {
        var api = await NewTenantAsync();
        Assert.Equal(200, (await api.Put("/costing/policy", Policy(method))).Status);
        var item = await ProductAsync(api, "A");
        var (supplier, supplierAccount) = await SeedSupplierAsync(api);
        var invoiceId = (await PurchaseAsync(api, supplier, item, 10, 10)).Data!["id"].S();
        await SellAsync(api, item, 4);

        var created = await PriceCorrectionAsync(api, invoiceId, 9, adjustVat: false, note: null);
        Assert.Equal(201, created.Status);
        var posted = await api.Post($"/purchase-invoice-corrections/{created.Data!["id"].S()}/post");
        Assert.Equal(200, posted.Status);
        var entry = await EntryAsync(api, posted.Data!["journalEntryId"].S());
        Assert.Equal(10, entry[supplierAccount]);        // تخفيض المستحق للمورد بالصافي وحده (بلا إشعار ضريبي)
        Assert.False(entry.ContainsKey("1131"));
        var inventoryShare = entry.GetValueOrDefault(MainSiteInventory);
        var consumedShare = entry.Where(e => e.Key != MainSiteInventory && e.Key != supplierAccount).Sum(e => e.Value);
        Assert.Equal(-10, inventoryShare + consumedShare);
        // آخر شراء: حصة المبيع على حساب فرق السعر؛ الوارد أولاً: على تكلفة المبيعات
        Assert.True(entry.ContainsKey(method == "last_purchase" ? "513" : "511"));
        await AssertBalancedAsync(api);
    }

    [Fact]
    public async Task Vat_difference_requires_the_supplier_note()
    {
        var api = await NewTenantAsync();
        var item = await ProductAsync(api, "A");
        var (supplier, _) = await SeedSupplierAsync(api);
        var invoiceId = (await PurchaseAsync(api, supplier, item, 10, 10)).Data!["id"].S();
        Assert.Equal(400, (await PriceCorrectionAsync(api, invoiceId, 12, adjustVat: true, note: null)).Status);
        Assert.Equal(400, (await PriceCorrectionAsync(api, invoiceId, 10)).Status); // لا فرق
    }

    [Fact]
    public async Task Quantity_increase_posts_a_linked_supplementary_invoice_that_cannot_be_deleted()
    {
        var api = await NewTenantAsync();
        var item = await ProductAsync(api, "A");
        var (supplier, _) = await SeedSupplierAsync(api);
        var invoiceId = (await PurchaseAsync(api, supplier, item, 10, 10)).Data!["id"].S();
        await SellAsync(api, item, 2);

        var created = await api.Post("/purchase-invoice-corrections", new
        {
            originalInvoiceId = invoiceId, type = "supplementary_quantity", reason = "وصلت كمية زائدة", supplierNoteNumber = "INV-2", supplierNoteDate = DateTime.Today,
            lines = new[] { new { originalLineId = await LineIdAsync(api, invoiceId), quantity = 5 } },
        });
        Assert.Equal(201, created.Status);
        var posted = await api.Post($"/purchase-invoice-corrections/{created.Data!["id"].S()}/post");
        Assert.Equal(200, posted.Status);
        var supplementary = posted.Data!["supplementaryInvoiceId"].S();
        Assert.False(string.IsNullOrEmpty(supplementary));
        Assert.Equal(13, (await api.Get($"/products/{item}")).Data!["currentStock"].D());
        Assert.Equal(409, (await api.Delete($"/purchase-invoices/{supplementary}")).Status);
        Assert.Equal(409, (await api.Post($"/purchase-invoice-corrections/{created.Data["id"].S()}/cancel", new { reason = "x" })).Status);
        await AssertBalancedAsync(api);
    }
}
