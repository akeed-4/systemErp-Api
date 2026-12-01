using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeCustody : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeCustody",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ConditionAtIssue = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReturnedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConditionAtReturn = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeCustody", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeCustody_Employee_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employee",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCustody_EmployeeId",
                table: "EmployeeCustody",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCustody_TenantId",
                table: "EmployeeCustody",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCustody_TenantId_EmployeeId_Status_IssuedAt",
                table: "EmployeeCustody",
                columns: new[] { "TenantId", "EmployeeId", "Status", "IssuedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeCustody_TenantId_SerialNumber",
                table: "EmployeeCustody",
                columns: new[] { "TenantId", "SerialNumber" },
                unique: true,
                filter: "[Status] = 'active' AND [SerialNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeCustody");
        }
    }
}
