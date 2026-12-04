using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// سياسة المنشأة لتسليم المبيعات واستلام المشتريات (AccountingSettings). المنشآت التي استخدمت «غير مسلّمة/غير مستلمة» تبقى مفعّلة كما كانت،
    /// وغيرها والمنشآت الجديدة معطّلة. لا يمس أي فاتورة أو حركة أو قيد قائم.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261205090000_DeliveryReceiptPolicy")]
    public partial class DeliveryReceiptPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SalesDeliveryManagementEnabled", table: "AccountingSettings", type: "bit", nullable: false, defaultValue: false);
            migrationBuilder.AddColumn<bool>(
                name: "PurchaseReceiptManagementEnabled", table: "AccountingSettings", type: "bit", nullable: false, defaultValue: false);

            migrationBuilder.Sql(@"
UPDATE s SET SalesDeliveryManagementEnabled = 1
FROM AccountingSettings s
WHERE EXISTS (SELECT 1 FROM SalesInvoice i WHERE i.TenantId = s.TenantId AND i.DeliveryDeferred = 1);
UPDATE s SET PurchaseReceiptManagementEnabled = 1
FROM AccountingSettings s
WHERE EXISTS (SELECT 1 FROM PurchaseInvoice i WHERE i.TenantId = s.TenantId AND i.DeliveryDeferred = 1);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "SalesDeliveryManagementEnabled", table: "AccountingSettings");
            migrationBuilder.DropColumn(name: "PurchaseReceiptManagementEnabled", table: "AccountingSettings");
        }
    }
}
