using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// مستند تصحيح فاتورة المشتريات المرحّلة وأسطره: جدولان جديدان لا يمسان أي جدول قائم. الأصل والتكميلية في PurchaseInvoice
    /// وسطر التصحيح على PurchaseInvoiceItem (Restrict: لا يُحذف ما صُحِّح)، ومسودة مفتوحة واحدة لكل فاتورة بفهرس فريد مشروط.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261207090000_PurchaseInvoiceCorrections")]
    public partial class PurchaseInvoiceCorrections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PurchaseInvoiceCorrection",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorrectionNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OriginalInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalInvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SupplierId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplierName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SupplierNoteNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SupplierNoteDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AdjustVat = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    OriginalInvoiceDiscount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CorrectedInvoiceDiscount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VatDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseNetDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseVatDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    InventoryAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpensedAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpensedAccountCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ExpensedAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SettlementAccountCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SettlementAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplementaryInvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SupplementaryInvoiceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    JournalEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CancelJournalEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PostedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseInvoiceCorrection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrection_PurchaseInvoice_OriginalInvoiceId",
                        column: x => x.OriginalInvoiceId,
                        principalTable: "PurchaseInvoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrection_PurchaseInvoice_SupplementaryInvoiceId",
                        column: x => x.SupplementaryInvoiceId,
                        principalTable: "PurchaseInvoice",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrection_Supplier_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "Supplier",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrection_Account_TenantId_ExpensedAccountId",
                        columns: x => new { x.TenantId, x.ExpensedAccountId },
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrection_Account_TenantId_SettlementAccountId",
                        columns: x => new { x.TenantId, x.SettlementAccountId },
                        principalTable: "Account",
                        principalColumns: new[] { "TenantId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseInvoiceCorrectionLine",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorrectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LineNo = table.Column<int>(type: "int", nullable: false),
                    OriginalLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    UnitFactor = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsStockLine = table.Column<bool>(type: "bit", nullable: false),
                    OriginalQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ReturnedQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OriginalUnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CorrectedUnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OriginalDiscount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CorrectedDiscount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VatRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OriginalVatAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CorrectedVatAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VatDifference = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BaseUnitCostDelta = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    StockMovementId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CostCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FromCostCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToCostCenterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReclassAmount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Discount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseInvoiceCorrectionLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrectionLine_PurchaseInvoiceCorrection_CorrectionId",
                        column: x => x.CorrectionId,
                        principalTable: "PurchaseInvoiceCorrection",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrectionLine_PurchaseInvoiceItem_OriginalLineId",
                        column: x => x.OriginalLineId,
                        principalTable: "PurchaseInvoiceItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PurchaseInvoiceCorrectionLine_Product_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Product",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId", table: "PurchaseInvoiceCorrection", column: "TenantId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId_CorrectionNumber", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "CorrectionNumber" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId_OriginalInvoiceId", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "OriginalInvoiceId" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_OpenDraft", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "OriginalInvoiceId" }, unique: true, filter: "[Status] = 'Draft'");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId_Date", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "Date" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId_ExpensedAccountId", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "ExpensedAccountId" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_TenantId_SettlementAccountId", table: "PurchaseInvoiceCorrection",
                columns: new[] { "TenantId", "SettlementAccountId" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_OriginalInvoiceId", table: "PurchaseInvoiceCorrection", column: "OriginalInvoiceId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_SupplementaryInvoiceId", table: "PurchaseInvoiceCorrection", column: "SupplementaryInvoiceId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrection_SupplierId", table: "PurchaseInvoiceCorrection", column: "SupplierId");

            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_TenantId", table: "PurchaseInvoiceCorrectionLine", column: "TenantId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_TenantId_OriginalLineId", table: "PurchaseInvoiceCorrectionLine",
                columns: new[] { "TenantId", "OriginalLineId" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_TenantId_StockMovementId", table: "PurchaseInvoiceCorrectionLine",
                columns: new[] { "TenantId", "StockMovementId" });
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_CorrectionId", table: "PurchaseInvoiceCorrectionLine", column: "CorrectionId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_OriginalLineId", table: "PurchaseInvoiceCorrectionLine", column: "OriginalLineId");
            migrationBuilder.CreateIndex(name: "IX_PurchaseInvoiceCorrectionLine_ItemId", table: "PurchaseInvoiceCorrectionLine", column: "ItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PurchaseInvoiceCorrectionLine");
            migrationBuilder.DropTable(name: "PurchaseInvoiceCorrection");
        }
    }
}
