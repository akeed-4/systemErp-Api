using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollDisbursements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DisbursementVersion",
                table: "PayrollRun",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PayrollDisbursement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisbursementNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PayrollRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EmployeeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentMethodCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PaymentAccountCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PaymentAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayrollDisbursement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayrollDisbursement_Employee_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employee",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayrollDisbursement_PayrollRun_PayrollRunId",
                        column: x => x.PayrollRunId,
                        principalTable: "PayrollRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PayrollDisbursement_EmployeeId",
                table: "PayrollDisbursement",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollDisbursement_PayrollRunId",
                table: "PayrollDisbursement",
                column: "PayrollRunId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollDisbursement_TenantId",
                table: "PayrollDisbursement",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PayrollDisbursement_TenantId_DisbursementNumber",
                table: "PayrollDisbursement",
                columns: new[] { "TenantId", "DisbursementNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayrollDisbursement_TenantId_PayrollRunId_EmployeeId_Status",
                table: "PayrollDisbursement",
                columns: new[] { "TenantId", "PayrollRunId", "EmployeeId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PayrollDisbursement");

            migrationBuilder.DropColumn(
                name: "DisbursementVersion",
                table: "PayrollRun");
        }
    }
}
