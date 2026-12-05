using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>
/// العنوان الوطني (المرحلتان 1 و2): عناوين العميل المتعددة بحقول العنوان الوطني وحالة التحقق، ولقطة عنوان التوصيل على فاتورة البيع
/// وبيان التسليم، وأن تعديل عناوين العميل لا يغيّر المستندات السابقة، وأن العنوان المختصر غير إلزامي للفاتورة.
/// </summary>
[Collection("api")]
public class CustomerAddressTests : TestBase
{
    public CustomerAddressTests(ErpFactory f) : base(f) { }

    private static void Is(int expected, Res r, string what) => Assert.True(r.Status == expected, $"{what}: {r.Status} {r.Body?.ToJsonString()}");

    private static object Address(string name, string shortAddress = "rrrd 2929", string street = "طريق الملك فهد", bool isDefault = false,
        string buildingNo = "1234", string postalCode = "12345", string additionalNo = "5678", string? address = null, string? source = null,
        string country = "SA") => new
    {
        name, address, shortAddress, country, city = "الرياض", district = "العليا", street, buildingNo, postalCode, additionalNo,
        latitude = 24.7136m, longitude = 46.6753m, contactName = "مستلم", contactPhone = "0500000000", isDefault, isActive = true, source,
    };

    private static string Path(Guid customer) => $"/customers/{customer}/delivery-locations";

    private async Task<Res> SaleAsync(Client api, Guid customer, object? delivery = null, bool shipping = false, string status = "posted")
    {
        var product = await SeedProductAsync(api, stock: 50);
        var body = new Dictionary<string, object?>
        {
            ["kind"] = "sales", ["invoiceType"] = "simplified", ["paymentMethod"] = "credit", ["partyId"] = customer, ["status"] = status,
            ["requiresShipping"] = shipping,
            ["items"] = new object[] { new { itemId = product, quantity = 2, unitPrice = 100, vatRate = 15 } },
        };
        if (delivery != null)
            foreach (var p in delivery.GetType().GetProperties()) body[p.Name] = p.GetValue(delivery);
        return await api.Post("/sales-invoices", body);
    }

    [Fact]
    public async Task Customer_has_several_addresses_with_national_fields_one_default_and_server_side_verification()
    {
        var api = await NewTenantAsync();
        var (customer, _) = await SeedCustomerAsync(api);

        var home = await api.Post(Path(customer), Address("المنزل", isDefault: true));
        Is(200, home, "home");
        Assert.Equal("RRRD2929", home.Data!["shortAddress"].S());            // يُوحَّد بلا مسافات وبحروف كبيرة
        Assert.Equal("unverified", home.Data["verificationStatus"].S());
        Assert.Equal("manual", home.Data["source"].S());
        Assert.Contains("1234", home.Data["address"].S());                   // سطر العنوان يُركَّب من الحقول حين يُترك فارغاً

        // «سبل» لا يُقبل مصدراً من الواجهة؛ نسخ البطاقة يُقبل
        var office = await api.Post(Path(customer), Address("المكتب", shortAddress: "ABCD1234", isDefault: true, source: "spl"));
        Is(200, office, "office");
        Assert.Equal("manual", office.Data!["source"].S());
        var card = await api.Post(Path(customer), Address("من البطاقة", shortAddress: "ABCD5678", source: "customer_card"));
        Assert.Equal("customer_card", card.Data!["source"].S());

        // عنوان افتراضي فعال واحد
        var list = (await api.Get(Path(customer))).Data!.AsArray();
        Assert.Equal(3, list.Count);
        Assert.Single(list, l => l!["isDefault"]!.GetValue<bool>());
        Assert.True(list.First(l => l!["name"].S() == "المكتب")!["isDefault"]!.GetValue<bool>());

        // الصيغ: العنوان المختصر 4 حروف + 4 أرقام، وأرقام العنوان السعودي؛ والأجنبي حر
        Is(400, await api.Post(Path(customer), Address("خطأ", shortAddress: "RRR2929")), "short address");
        Is(400, await api.Post(Path(customer), Address("خطأ", buildingNo: "12")), "building");
        Is(400, await api.Post(Path(customer), Address("خطأ", postalCode: "1234")), "postal");
        Is(200, await api.Post(Path(customer), Address("دبي", country: "AE", buildingNo: "12", postalCode: "00000", additionalNo: "")), "foreign");
        Is(400, await api.Post(Path(customer), new { name = "بلا عنوان", isActive = true }), "no address at all");
    }

    [Fact]
    public async Task Invoice_delivery_snapshot_comes_from_the_chosen_address_and_ignores_later_edits()
    {
        var api = await NewTenantAsync();
        var (customer, _) = await SeedCustomerAsync(api);
        var location = (await api.Post(Path(customer), Address("المستودع", isDefault: true))).Data!;
        var locationId = location["id"].S();

        var sale = await SaleAsync(api, customer, new { deliveryLocationId = locationId });
        Is(201, sale, "sale");
        var inv = sale.Data!;
        Assert.Equal(locationId, inv["deliveryLocationId"].S());
        Assert.Equal("RRRD2929", inv["deliveryShortAddress"].S());
        Assert.Equal("1234", inv["deliveryBuildingNo"].S());
        Assert.Equal("طريق الملك فهد", inv["deliveryStreet"].S());
        Assert.Equal("مستلم", inv["deliveryContactName"].S());
        Assert.Equal(24.7136m, inv["deliveryLatitude"].D());
        Assert.Equal("unverified", inv["deliveryVerificationStatus"].S());
        // عنوان المشتري (للهيئة) لا يتغير بعنوان التوصيل
        Assert.True(string.IsNullOrEmpty(inv["partyStreet"].S()));

        // تعديل العنوان في بطاقة العميل لا يمس الفاتورة السابقة
        Is(200, await api.Put($"{Path(customer)}/{locationId}", Address("المستودع", street: "شارع جديد", shortAddress: "WXYZ9999", isDefault: true)), "edit address");
        var again = (await api.Get($"/sales-invoices/{inv["id"].S()}")).Data!;
        Assert.Equal("طريق الملك فهد", again["deliveryStreet"].S());
        Assert.Equal("RRRD2929", again["deliveryShortAddress"].S());

        // العنوان المستخدم في فاتورة يُعطَّل ولا يُحذف
        var del = await api.Delete($"{Path(customer)}/{locationId}");
        Is(200, del, "delete used");
        Assert.False(del.Data!["deleted"]!.GetValue<bool>());
        // والعنوان المعطّل لا يُختار لفاتورة جديدة
        Is(400, await SaleAsync(api, customer, new { deliveryLocationId = locationId }), "inactive address on a new invoice");
    }

    [Fact]
    public async Task Another_customers_address_is_rejected_and_a_typed_delivery_address_needs_no_saved_address()
    {
        var api = await NewTenantAsync();
        var (customer, _) = await SeedCustomerAsync(api);
        var (other, _) = await SeedCustomerAsync(api, name: "عميل آخر");
        var foreign = (await api.Post(Path(other), Address("لغيره"))).Data!["id"].S();
        Is(400, await SaleAsync(api, customer, new { deliveryLocationId = foreign }), "other customer's address");

        // عنوان توصيل مختلف مُدخل يدوياً بلا عنوان محفوظ
        var typed = await SaleAsync(api, customer, new { deliveryCity = "جدة", deliveryStreet = "التحلية", deliveryShortAddress = "jdda1111" });
        Is(201, typed, "typed delivery address");
        Assert.Equal("JDDA1111", typed.Data!["deliveryShortAddress"].S());
        Assert.Contains("جدة", typed.Data["deliveryAddress"].S());
        Is(400, await SaleAsync(api, customer, new { deliveryShortAddress = "BAD" }), "bad short address");
    }

    [Fact]
    public async Task Short_address_is_never_required_and_shipping_needs_only_some_location()
    {
        var api = await NewTenantAsync();
        var (customer, _) = await SeedCustomerAsync(api); // مدينة فقط بلا شارع ولا رابط

        // فاتورة عادية بلا أي عنوان
        Is(201, await SaleAsync(api, customer), "plain invoice");
        // تحتاج توصيلاً بلا أي موقع: تُرفض
        Is(400, await SaleAsync(api, customer, shipping: true), "shipping without location");
        // يكفي رابط موقع، أو عنوان توصيل، بلا عنوان مختصر ولا عنوان وطني كامل
        Is(201, await SaleAsync(api, customer, new { deliveryLocationUrl = "https://maps.google.com/?q=24.7,46.6" }, shipping: true), "shipping with link");
        Is(201, await SaleAsync(api, customer, new { deliveryAddress = "خلف المسجد، حي النرجس" }, shipping: true), "shipping with address line");
    }

    [Fact]
    public async Task Delivery_note_from_invoice_carries_the_delivery_snapshot_for_the_driver()
    {
        var api = await NewTenantAsync();
        var (customer, _) = await SeedCustomerAsync(api);
        var locationId = (await api.Post(Path(customer), Address("الفرع", isDefault: true))).Data!["id"].S();
        var sale = await SaleAsync(api, customer, new { deliveryLocationId = locationId });
        Is(201, sale, "sale");
        var invoiceId = sale.Data!["id"].S();
        var line = sale.Data["items"]![0]!["id"].S();

        var source = (await api.Get($"/deliverynotes/sources/sales-invoice/{invoiceId}")).Data!;
        Assert.Equal("RRRD2929", source["deliveryShortAddress"].S());
        Assert.Equal(locationId, source["deliveryLocationId"].S());

        var note = await api.Post("/deliverynotes", new
        {
            type = "sales_delivery", sourceType = "sales_invoice", sourceId = invoiceId, partyName = "x", date = DateTime.UtcNow,
            items = new[] { new { sourceLineId = line, itemId = Guid.NewGuid(), itemName = "x", deliveredQty = 1m, unitPrice = 1, vatRate = 0 } },
        });
        Is(200, note, "note");
        var n = note.Data!;
        Assert.Equal(locationId, n["deliveryLocationId"].S());
        Assert.Equal("RRRD2929", n["deliveryShortAddress"].S());
        Assert.Equal("1234", n["deliveryBuildingNo"].S());
        Assert.Equal("0500000000", n["deliveryContactPhone"].S());
        Assert.Equal(46.6753m, n["deliveryLongitude"].D());

        // تعديل عنوان العميل بعد البيان لا يغيّره
        Is(200, await api.Put($"{Path(customer)}/{locationId}", Address("الفرع", street: "تغيّر", isDefault: true)), "edit");
        Assert.Equal("طريق الملك فهد", (await api.Get($"/deliverynotes/{n["id"].S()}")).Data!["deliveryStreet"].S());
    }
}
