using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Service.Data.Migrations;

[DbContext(typeof(ErpDbContext))]
[Migration("20261112130000_ZatcaScheduledSubmissions")]
public partial class ZatcaScheduledSubmissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ZatcaScheduledSubmissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ScheduledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                LeaseUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                AttemptCount = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                LastMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
            },
            constraints: table => table.PrimaryKey("PK_ZatcaScheduledSubmissions", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_ZatcaScheduledSubmissions_Status_ScheduledAtUtc",
            table: "ZatcaScheduledSubmissions",
            columns: new[] { "Status", "ScheduledAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_ZatcaScheduledSubmissions_TenantId_InvoiceId_Status",
            table: "ZatcaScheduledSubmissions",
            columns: new[] { "TenantId", "InvoiceId", "Status" },
            unique: true,
            filter: "[Status] IN ('scheduled', 'processing')");
        migrationBuilder.CreateIndex(
            name: "IX_ZatcaScheduledSubmissions_TenantId",
            table: "ZatcaScheduledSubmissions",
            column: "TenantId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ZatcaScheduledSubmissions");
    }
}
