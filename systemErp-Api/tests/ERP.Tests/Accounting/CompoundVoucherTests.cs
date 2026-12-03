using ERP.Tests.Infrastructure;

namespace ERP.Tests;

/// <summary>
/// سندات القبض والصرف المركّبة: خزينة واحدة مقابل عدة حسابات، قيد متوازن سطراً لكل حساب، سداد فواتير متعددة من سطورها،
/// دفعة مقدمة لسطر طرف بلا فاتورة، والتعديل والحذف، دون التأثير على السند العادي.
/// </summary>
[Collection("api")]
public class CompoundVoucherTests : TestBase
{
    public CompoundVoucherTests(ErpFactory f) : base(f) { }

    private static async Task<decimal> BalanceAsync(Client api, string code) => (await api.Get($"/accounts/ByCode/{code}")).Data!["balance"].D();

    private static object CreditSale(Guid customer, decimal price)
        => new
        {
            kind = "sales", invoiceType = "simplified", paymentMethod = "credit", partyId = customer,
            items = new[] { new { itemName = "خدمة", quantity = 1, unitPrice = price, vatRate = 15 } },
        };

    private static object Compound(string type, params object[] lines)
        => new { type, isCompound = true, partyName = "متعدد", treasuryAccountCode = "1111", paymentMethod = "cash", lines };

    [Fact]
    public async Task Compound_receipt_settles_several_invoices_records_an_advance_and_posts_a_balanced_entry()
    {
        var api = await NewTenantAsync();
        var (customer, account) = await SeedCustomerAsync(api);
        var first = (await api.PostInvoice(CreditSale(customer, 100))).Data!["id"].S();  // 115
        var second = (await api.PostInvoice(CreditSale(customer, 200))).Data!["id"].S(); // 230
        var cashBefore = await BalanceAsync(api, "1111");

        // مرفوض: فاتورة بأكثر من متبقيها، فاتورة مكررة، فاتورة على حساب ليس حساب عميل، حساب رئيسي
        Assert.Equal(400, (await api.Post("/vouchers", Compound("receipt", new { accountCode = account, amount = 200m, invoiceId = first }))).Status);
        Assert.Equal(400, (await api.Post("/vouchers", Compound("receipt",
            new { accountCode = account, amount = 10m, invoiceId = first }, new { accountCode = account, amount = 10m, invoiceId = first }))).Status);
        Assert.Equal(400, (await api.Post("/vouchers", Compound("receipt", new { accountCode = "421", amount = 10m, invoiceId = first }))).Status);
        Assert.Equal(400, (await api.Post("/vouchers", Compound("receipt", new { accountCode = "42", amount = 10m }))).Status);
        Assert.Equal(400, (await api.Post("/vouchers", Compound("receipt"))).Status);

        // فاتورتان كاملتان + دفعة مقدمة للعميل + إيراد آخر بضريبة متضمَّنة
        var voucher = await api.Post("/vouchers", Compound("receipt",
            new { accountCode = account, amount = 115m, invoiceId = first, description = "سداد الأولى" },
            new { accountCode = account, amount = 100m, invoiceId = second },
            new { accountCode = account, amount = 50m, description = "دفعة مقدمة" },
            new { accountCode = "421", amount = 115m, vatAmount = 15m, description = "إيراد آخر" }));
        Assert.True(voucher.Success, voucher.Body?.ToJsonString());
        var data = voucher.Data!;
        Assert.True(data["isCompound"]!.GetValue<bool>());
        Assert.Equal(380m, data["amount"].D());
        Assert.Equal(15m, data["vatAmount"].D());
        Assert.Equal(4, data["lines"]!.AsArray().Count);
        Assert.Equal(new[] { 115m, 100m }, data["allocations"]!.AsArray().Select(a => a!["amount"].D()));

        Assert.Equal(0, (await api.Get(await api.InvoicePath(first, ""))).Data!["amountDue"].D());
        Assert.Equal(130, (await api.Get(await api.InvoicePath(second, ""))).Data!["amountDue"].D());
        Assert.Equal(cashBefore + 380m, await BalanceAsync(api, "1111"));
        // العميل: 345 فواتير − 265 مقبوض = 80
        Assert.Equal(80m, (await api.Get($"/customers/{customer}")).Data!["currentBalance"].D());

        // أعمار الديون: الدفعة المقدمة غير موزّعة
        var row = (await api.Get("/reports/Aging?type=receivable")).Data!["rows"]!.AsArray().Single(r => r!["partyId"].G() == customer)!;
        Assert.Equal(130, row["totalDue"].D()); Assert.Equal(50, row["unallocated"].D());

        // القيد متوازن: مدين الخزينة = دائن الحسابات + الضريبة
        var entry = await api.Get($"/journalentries/{data["journalEntryId"].S()}");
        var lines = entry.Data!["lines"]!.AsArray();
        Assert.Equal(lines.Sum(l => l!["debit"].D()), lines.Sum(l => l!["credit"].D()));
        Assert.Equal(380m, lines.Sum(l => l!["debit"].D()));
        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);

        // التعديل يعيد الترحيل ويعيد متبقي الفاتورة الثانية؛ ولا يتحول السند إلى عادي
        var id = data["id"].S();
        var edited = await api.Put($"/vouchers/{id}", Compound("receipt", new { accountCode = account, amount = 115m, invoiceId = first }));
        Assert.True(edited.Success, edited.Body?.ToJsonString());
        Assert.Equal(230, (await api.Get(await api.InvoicePath(second, ""))).Data!["amountDue"].D());
        Assert.Equal(cashBefore + 115m, await BalanceAsync(api, "1111"));
        Assert.Equal(409, (await api.Put($"/vouchers/{id}", new { type = "receipt", amount = 10m, partyName = "عميل", partyAccountCode = account,
            treasuryAccountCode = "1111", paymentMethod = "cash" })).Status);

        // الحذف يعكس كل شيء
        Assert.Equal(200, (await api.Delete($"/vouchers/{id}")).Status);
        Assert.Equal(115, (await api.Get(await api.InvoicePath(first, ""))).Data!["amountDue"].D());
        Assert.Equal(cashBefore, await BalanceAsync(api, "1111"));
    }

    [Fact]
    public async Task Compound_payment_pays_a_supplier_and_expenses_with_input_vat_and_keeps_simple_vouchers_unchanged()
    {
        var api = await NewTenantAsync();
        var (_, supplierAccount) = await SeedSupplierAsync(api);
        var cashBefore = await BalanceAsync(api, "1111");

        var voucher = await api.Post("/vouchers", Compound("payment",
            new { accountCode = supplierAccount, amount = 300m, description = "دفعة للمورد" },
            new { accountCode = "521", amount = 115m, vatAmount = 15m, description = "كهرباء" },
            new { accountCode = "521", amount = 50m, description = "مياه" }));
        Assert.True(voucher.Success, voucher.Body?.ToJsonString());
        Assert.Equal(465m, voucher.Data!["amount"].D());
        Assert.StartsWith("PV-", voucher.Data["voucherNumber"].S());
        Assert.Equal(cashBefore - 465m, await BalanceAsync(api, "1111"));
        // المورد دائن الطبيعة: الدفعة المقدمة له تجعل رصيده −300
        Assert.Equal(-300m, await BalanceAsync(api, supplierAccount));

        var entry = await api.Get($"/journalentries/{voucher.Data["journalEntryId"].S()}");
        var lines = entry.Data!["lines"]!.AsArray();
        Assert.Equal(465m, lines.Sum(l => l!["debit"].D()));
        Assert.Equal(465m, lines.Sum(l => l!["credit"].D()));
        Assert.Contains(lines, l => l!["notes"]?.ToString() == "كهرباء" && l["debit"].D() == 100m);

        // السند العادي كما هو (بلا سطور)
        var simple = await api.Post("/vouchers", new { type = "payment", amount = 20m, partyName = "مورد", partyAccountCode = supplierAccount,
            treasuryAccountCode = "1111", paymentMethod = "cash" });
        Assert.True(simple.Success);
        Assert.False(simple.Data!["isCompound"]!.GetValue<bool>());
        Assert.Empty(simple.Data["lines"]!.AsArray());
        var (d, c) = Totals(await api.Get("/reports/TrialBalance")); Assert.Equal(d, c);
    }
}
