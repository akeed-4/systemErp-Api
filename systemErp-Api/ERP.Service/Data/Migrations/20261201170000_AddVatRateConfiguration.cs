using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

[DbContext(typeof(ErpDbContext))]
[Migration("20261201170000_AddVatRateConfiguration")]
public partial class AddVatRateConfiguration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "VatRateConfiguration",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Rate = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
            },
            constraints: table => table.PrimaryKey("PK_VatRateConfiguration", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_VatRateConfiguration_TenantId",
            table: "VatRateConfiguration",
            column: "TenantId");

        migrationBuilder.CreateIndex(
            name: "IX_VatRateConfiguration_TenantId_EffectiveFrom",
            table: "VatRateConfiguration",
            columns: new[] { "TenantId", "EffectiveFrom" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "VatRateConfiguration");
}
