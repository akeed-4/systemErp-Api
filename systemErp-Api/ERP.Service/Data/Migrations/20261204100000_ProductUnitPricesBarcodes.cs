using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>وحدات الصنف: أسعار البيع والشراء لكل وحدة وخصائصها، وباركودات الوحدات الفريدة في المنشأة.</summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261204100000_ProductUnitPricesBarcodes")]
    public partial class ProductUnitPricesBarcodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowPurchase",
                table: "ProductUnit",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowSale",
                table: "ProductUnit",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "ProductUnit",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "ProductUnit",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PurchasePrice",
                table: "ProductUnit",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SellingPrice",
                table: "ProductUnit",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductUnitBarcode",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UnitCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Barcode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    BarcodeType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductUnitBarcode", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductUnitBarcode_Product_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductUnitBarcode_ProductId",
                table: "ProductUnitBarcode",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductUnitBarcode_TenantId",
                table: "ProductUnitBarcode",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductUnitBarcode_TenantId_Barcode",
                table: "ProductUnitBarcode",
                columns: new[] { "TenantId", "Barcode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductUnitBarcode");

            migrationBuilder.DropColumn(
                name: "AllowPurchase",
                table: "ProductUnit");

            migrationBuilder.DropColumn(
                name: "AllowSale",
                table: "ProductUnit");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "ProductUnit");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "ProductUnit");

            migrationBuilder.DropColumn(
                name: "PurchasePrice",
                table: "ProductUnit");

            migrationBuilder.DropColumn(
                name: "SellingPrice",
                table: "ProductUnit");
        }
    }
}
