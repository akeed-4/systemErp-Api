using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

/// <summary>
/// العنوان المختصر للعنوان الوطني (العميل والمورد والجهة البنكية وفاتورة البيع)، ورابط موقع العميل (العميل وفاتورة البيع وبيان التسليم)،
/// وعلم «تحتاج توصيلاً» لفاتورة البيع. أعمدة اختيارية فالبيانات القائمة كما هي.
/// </summary>
[DbContext(typeof(ErpDbContext))]
[Migration("20261201190000_NationalShortAddressAndShipping")]
public partial class NationalShortAddressAndShipping : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var table in new[] { "Customer", "Supplier", "BankEntity" })
            migrationBuilder.AddColumn<string>(name: "ShortAddress", table: table, type: "nvarchar(16)", maxLength: 16, nullable: true);
        migrationBuilder.AddColumn<string>(name: "LocationUrl", table: "Customer", type: "nvarchar(1000)", maxLength: 1000, nullable: true);

        migrationBuilder.AddColumn<string>(name: "PartyShortAddress", table: "SalesInvoice", type: "nvarchar(16)", maxLength: 16, nullable: true);
        migrationBuilder.AddColumn<string>(name: "PartyLocationUrl", table: "SalesInvoice", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
        migrationBuilder.AddColumn<bool>(name: "RequiresShipping", table: "SalesInvoice", type: "bit", nullable: false, defaultValue: false);

        migrationBuilder.AddColumn<string>(name: "DeliveryLocationUrl", table: "DeliveryNote", type: "nvarchar(1000)", maxLength: 1000, nullable: true);

        migrationBuilder.CreateIndex(name: "IX_Customer_TenantId_ShortAddress", table: "Customer", columns: new[] { "TenantId", "ShortAddress" });
        migrationBuilder.CreateIndex(name: "IX_SalesInvoice_TenantId_PartyShortAddress", table: "SalesInvoice", columns: new[] { "TenantId", "PartyShortAddress" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_SalesInvoice_TenantId_PartyShortAddress", table: "SalesInvoice");
        migrationBuilder.DropIndex(name: "IX_Customer_TenantId_ShortAddress", table: "Customer");
        migrationBuilder.DropColumn(name: "DeliveryLocationUrl", table: "DeliveryNote");
        migrationBuilder.DropColumn(name: "RequiresShipping", table: "SalesInvoice");
        migrationBuilder.DropColumn(name: "PartyLocationUrl", table: "SalesInvoice");
        migrationBuilder.DropColumn(name: "PartyShortAddress", table: "SalesInvoice");
        migrationBuilder.DropColumn(name: "LocationUrl", table: "Customer");
        foreach (var table in new[] { "Customer", "Supplier", "BankEntity" })
            migrationBuilder.DropColumn(name: "ShortAddress", table: table);
    }
}
