using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>لقطة معامل الوحدة في أسطر العروض والأوامر وبيانات التسليم والتحويلات (القائمة = 1)، ووحدة العدّ في الجرد.</summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261204110000_DocumentUnitFactors")]
    public partial class DocumentUnitFactors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "UnitFactor",
                table: "StockTransferItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitFactor",
                table: "QuotationItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<string>(
                name: "CountUnit",
                table: "InventoryCountLine",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CountUnitFactor",
                table: "InventoryCountLine",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "CountUnitQuantity",
                table: "InventoryCountLine",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitFactor",
                table: "DeliveryNoteItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitFactor",
                table: "CommercialOrderItem",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnitFactor",
                table: "StockTransferItem");

            migrationBuilder.DropColumn(
                name: "UnitFactor",
                table: "QuotationItem");

            migrationBuilder.DropColumn(
                name: "CountUnit",
                table: "InventoryCountLine");

            migrationBuilder.DropColumn(
                name: "CountUnitFactor",
                table: "InventoryCountLine");

            migrationBuilder.DropColumn(
                name: "CountUnitQuantity",
                table: "InventoryCountLine");

            migrationBuilder.DropColumn(
                name: "UnitFactor",
                table: "DeliveryNoteItem");

            migrationBuilder.DropColumn(
                name: "UnitFactor",
                table: "CommercialOrderItem");
        }
    }
}
