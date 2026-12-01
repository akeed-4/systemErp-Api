using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeCompensationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EmployeeGosiRate",
                table: "PayrollLine",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "EmployerGosiRate",
                table: "PayrollLine",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RecurringDeductions",
                table: "PayrollLine",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "EmployeeCompensationHistory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BasicSalary = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    HousingAllowance = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TransportAllowance = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherAllowances = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RecurringDeductions = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EmployeeGosiRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    EmployerGosiRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeCompensationHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeCompensationHistory_Employee_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employee",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCompensationHistory_EmployeeId",
                table: "EmployeeCompensationHistory",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCompensationHistory_TenantId",
                table: "EmployeeCompensationHistory",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCompensationHistory_TenantId_EmployeeId_EffectiveFrom",
                table: "EmployeeCompensationHistory",
                columns: new[] { "TenantId", "EmployeeId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.Sql(
                "INSERT INTO [EmployeeCompensationHistory] ([Id], [EmployeeId], [EffectiveFrom], [BasicSalary], [HousingAllowance], [TransportAllowance], [OtherAllowances], [RecurringDeductions], [EmployeeGosiRate], [EmployerGosiRate], [Reason], [Notes], [TenantId], [CreatedAt], [UpdatedAt]) " +
                "SELECT NEWID(), e.[Id], CONVERT(date, e.[HireDate]), e.[BasicSalary], e.[HousingAllowance], e.[TransportAllowance], e.[OtherAllowances], 0, e.[EmployeeGosiRate], e.[EmployerGosiRate], N'legacy_baseline', NULL, e.[TenantId], SYSUTCDATETIME(), NULL " +
                "FROM [Employee] AS e WHERE NOT EXISTS (SELECT 1 FROM [EmployeeCompensationHistory] AS h WHERE h.[TenantId] = e.[TenantId] AND h.[EmployeeId] = e.[Id]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeCompensationHistory");

            migrationBuilder.DropColumn(
                name: "EmployeeGosiRate",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "EmployerGosiRate",
                table: "PayrollLine");

            migrationBuilder.DropColumn(
                name: "RecurringDeductions",
                table: "PayrollLine");
        }
    }
}
