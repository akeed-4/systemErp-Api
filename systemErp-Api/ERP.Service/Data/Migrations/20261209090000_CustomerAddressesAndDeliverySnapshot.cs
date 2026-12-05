using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// العنوان الوطني (المرحلتان 1 و2):
    /// - عناوين العميل (CustomerDeliveryLocation): العنوان المختصر وحقول العنوان الوطني ورابط الموقع، وحالة التحقق وتاريخه ومصدر البيانات.
    /// - فاتورة البيع: لقطة عنوان توصيل منفصلة عن عنوان المشتري (Party*)، فارغة للفواتير القائمة فتُسلَّم على عنوان المشتري كما كانت.
    /// - بيان التسليم: حقول العنوان الوطني وجهة الاتصال في لقطة التوصيل.
    /// أعمدة اختيارية فقط (والإلزامية بقيم افتراضية)؛ لا يمس أي قيد أو رصيد أو عنوان مشترٍ قائم.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261209090000_CustomerAddressesAndDeliverySnapshot")]
    public partial class CustomerAddressesAndDeliverySnapshot : Migration
    {
        private static readonly (string Name, int Length)[] LocationColumns =
        {
            ("ShortAddress", 16), ("Street", 200), ("BuildingNo", 10), ("PostalCode", 10), ("AdditionalNo", 10), ("LocationUrl", 1000),
        };

        private static readonly (string Name, int Length)[] SnapshotColumns =
        {
            ("DeliveryShortAddress", 16), ("DeliveryBuildingNo", 10), ("DeliveryStreet", 200), ("DeliveryDistrict", 100), ("DeliveryCity", 100),
            ("DeliveryPostalCode", 10), ("DeliveryAdditionalNo", 10), ("DeliveryContactName", 150), ("DeliveryContactPhone", 30),
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------- عناوين العميل ----------
            foreach (var (name, length) in LocationColumns)
                migrationBuilder.AddColumn<string>(name: name, table: "CustomerDeliveryLocation", type: $"nvarchar({length})", maxLength: length, nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "Country", table: "CustomerDeliveryLocation", type: "nvarchar(2)", maxLength: 2, nullable: false, defaultValue: "SA");
            migrationBuilder.AddColumn<string>(
                name: "VerificationStatus", table: "CustomerDeliveryLocation", type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "unverified");
            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt", table: "CustomerDeliveryLocation", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "Source", table: "CustomerDeliveryLocation", type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "manual");
            migrationBuilder.CreateIndex(
                name: "IX_CustomerDeliveryLocation_TenantId_ShortAddress", table: "CustomerDeliveryLocation", columns: new[] { "TenantId", "ShortAddress" });

            // ---------- لقطة عنوان التوصيل على فاتورة البيع ----------
            migrationBuilder.AddColumn<Guid>(name: "DeliveryLocationId", table: "SalesInvoice", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<string>(name: "DeliveryAddress", table: "SalesInvoice", type: "nvarchar(500)", maxLength: 500, nullable: true);
            foreach (var (name, length) in SnapshotColumns)
                migrationBuilder.AddColumn<string>(name: name, table: "SalesInvoice", type: $"nvarchar({length})", maxLength: length, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "DeliveryLatitude", table: "SalesInvoice", type: "decimal(9,6)", precision: 9, scale: 6, nullable: true);
            migrationBuilder.AddColumn<decimal>(name: "DeliveryLongitude", table: "SalesInvoice", type: "decimal(9,6)", precision: 9, scale: 6, nullable: true);
            migrationBuilder.AddColumn<string>(name: "DeliveryLocationUrl", table: "SalesInvoice", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
            migrationBuilder.AddColumn<string>(name: "DeliveryVerificationStatus", table: "SalesInvoice", type: "nvarchar(20)", maxLength: 20, nullable: true);
            migrationBuilder.CreateIndex(
                name: "IX_SalesInvoice_TenantId_DeliveryLocationId", table: "SalesInvoice", columns: new[] { "TenantId", "DeliveryLocationId" });

            // ---------- حقول العنوان الوطني في لقطة بيان التسليم ----------
            foreach (var (name, length) in SnapshotColumns)
                migrationBuilder.AddColumn<string>(name: name, table: "DeliveryNote", type: $"nvarchar({length})", maxLength: length, nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (name, _) in SnapshotColumns) migrationBuilder.DropColumn(name: name, table: "DeliveryNote");

            migrationBuilder.DropIndex(name: "IX_SalesInvoice_TenantId_DeliveryLocationId", table: "SalesInvoice");
            foreach (var name in new[] { "DeliveryLocationId", "DeliveryAddress", "DeliveryLatitude", "DeliveryLongitude", "DeliveryLocationUrl", "DeliveryVerificationStatus" })
                migrationBuilder.DropColumn(name: name, table: "SalesInvoice");
            foreach (var (name, _) in SnapshotColumns) migrationBuilder.DropColumn(name: name, table: "SalesInvoice");

            migrationBuilder.DropIndex(name: "IX_CustomerDeliveryLocation_TenantId_ShortAddress", table: "CustomerDeliveryLocation");
            foreach (var name in new[] { "Country", "VerificationStatus", "VerifiedAt", "Source" })
                migrationBuilder.DropColumn(name: name, table: "CustomerDeliveryLocation");
            foreach (var (name, _) in LocationColumns) migrationBuilder.DropColumn(name: name, table: "CustomerDeliveryLocation");
        }
    }
}
