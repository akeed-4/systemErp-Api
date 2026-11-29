using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>
/// مرتجع الفاتورة يأخذ حالة تسليم/استلام أصلها، وحالة الأصل هي ما يحدد حركة مخزون المرتجع:
/// مرتجع البيع «غير المسلّمة» يُخصم من غير المسلَّم بلا حركة، ومرتجع «المسلّمة» يعيد للمخزون؛ ومرتجع الشراء «غير المستلمة» بلا حركة.
/// وتغيير حالة الفاتورة بعد مرتجع مرحّل ممنوع (كان يعيد ترحيلها بحالة جديدة ويُبقي المرتجع على القديمة فتنقلب الحركة المستودعية).
/// </summary>
[Collection("api")]
public class DeferredDeliveryReturnTests : TestBase
{
    public DeferredDeliveryReturnTests(ErpFactory f) : base(f) { }

    private static object Sale(Guid product, decimal qty, bool deferred) => new
    {
        kind = "sales", invoiceType = "simplified", paymentMethod = "cash", deliveryDeferred = deferred,
        items = new[] { new { itemId = product, quantity = qty, unitPrice = 100, vatRate = 15 } },
    };

    private static object Purchase(Guid supplier, Guid product, decimal qty, bool deferred) => new
    {
        kind = "purchase", invoiceType = "simplified", paymentMethod = "credit", partyId = supplier, deliveryDeferred = deferred,
        items = new[] { new { itemId = product, quantity = qty, unitPrice = 40, vatRate = 15 } },
    };

    private static async Task<decimal> StockAsync(Client api, Guid product)
        => (await api.Get($"/products/{product}")).Data!["currentStock"].D();

    [Fact]
    public async Task Sales_return_of_undelivered_invoice_inherits_status_and_moves_no_stock()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api, stock: 10);

        var sale = await api.Post("/sales-invoices", Sale(product, 5, deferred: true));
        Assert.Equal(201, sale.Status);
        Assert.Equal(10, await StockAsync(api, product)); // غير مسلّمة: لا صرف عند الترحيل

        var ret = await api.Post("/sales-returns/from-invoice", new { originalInvoiceId = sale.Data!["id"].S(), returnReason = "إلغاء جزئي", lines = new[] { new { itemId = product, quantity = 2 } } });
        Assert.Equal(200, ret.Status);
        Assert.Equal(10, await StockAsync(api, product)); // من غير المسلَّم: لا إدخال (لم يخرج أصلاً)

        var read = await api.Get($"/sales-returns/{ret.Data!["id"].S()}");
        Assert.True(read.Data!["deliveryDeferred"]!.GetValue<bool>()); // حالة الأصل
    }

    [Fact]
    public async Task Sales_return_of_delivered_invoice_returns_stock_and_reads_delivered()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api, stock: 10);

        var sale = await api.Post("/sales-invoices", Sale(product, 5, deferred: false));
        Assert.Equal(201, sale.Status);
        Assert.Equal(5, await StockAsync(api, product));

        var ret = await api.Post("/sales-returns/from-invoice", new { originalInvoiceId = sale.Data!["id"].S(), returnReason = "تالف", lines = new[] { new { itemId = product, quantity = 2 } } });
        Assert.Equal(200, ret.Status);
        Assert.Equal(7, await StockAsync(api, product));

        var read = await api.Get($"/sales-returns/{ret.Data!["id"].S()}");
        Assert.False(read.Data!["deliveryDeferred"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Changing_delivery_status_after_a_posted_return_is_rejected()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api, stock: 10);

        var sale = await api.Post("/sales-invoices", Sale(product, 5, deferred: true));
        Assert.Equal(201, sale.Status);
        var saleId = sale.Data!["id"].S();
        Assert.Equal(200, (await api.Post("/sales-returns/from-invoice", new { originalInvoiceId = saleId, returnReason = "إلغاء جزئي", lines = new[] { new { itemId = product, quantity = 2 } } })).Status);

        // «غير مسلّمة» ← «مسلّمة» كان سيصرف 5 والمرتجع لم يُدخل شيئاً: المخزون 5 بدل 7
        Assert.Equal(409, (await api.Put($"/sales-invoices/{saleId}", Sale(product, 5, deferred: false))).Status);
        Assert.Equal(10, await StockAsync(api, product)); // لم يتغير شيء
    }

    [Fact]
    public async Task Purchase_return_of_unreceived_invoice_inherits_status_and_moves_no_stock()
    {
        var api = await NewTenantAsync();
        var product = await SeedProductAsync(api, stock: 10);
        var (supplier, _) = await SeedSupplierAsync(api);

        var purchase = await api.Post("/purchase-invoices", Purchase(supplier, product, 6, deferred: true));
        Assert.Equal(201, purchase.Status);
        Assert.Equal(10, await StockAsync(api, product)); // غير مستلمة: لا إدخال

        var ret = await api.Post("/purchase-returns/from-invoice", new { originalInvoiceId = purchase.Data!["id"].S(), returnReason = "إلغاء جزئي", lines = new[] { new { itemId = product, quantity = 2 } } });
        Assert.Equal(200, ret.Status);
        Assert.Equal(10, await StockAsync(api, product)); // من غير المستلَم: لا إخراج (لم يدخل أصلاً)

        var read = await api.Get($"/purchase-returns/{ret.Data!["id"].S()}");
        Assert.True(read.Data!["deliveryDeferred"]!.GetValue<bool>());

        Assert.Equal(409, (await api.Put($"/purchase-invoices/{purchase.Data["id"].S()}", Purchase(supplier, product, 6, deferred: false))).Status);
    }
}
