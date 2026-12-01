using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddHrPayrollSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "OvertimeBasicPremiumPercent",
                table: "PayrollLine",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 50m);

            migrationBuilder.AddColumn<int>(
                name: "WorkHoursPerDay",
                table: "PayrollLine",
                type: "int",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.CreateTable(
                name: "HrPayrollSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WorkHoursPerDay = table.Column<int>(type: "int", nullable: false),
                    OvertimeBasicPremiumPercent = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HrPayrollSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HrPayrollSettings_TenantId",
                table: "HrPayrollSettings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_HrPayrollSettings_TenantId_EffectiveFrom",
                table: "HrPayrollSettings",
                columns: new[] { "TenantId", "EffectiveFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HrPayrollSettings");

            migrationBuilder.DropColumn(
                name: "OvertimeBasicPremiumPercent",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "WorkHoursPerDay",
                table: "PayrollLine");
        }
    }
}
