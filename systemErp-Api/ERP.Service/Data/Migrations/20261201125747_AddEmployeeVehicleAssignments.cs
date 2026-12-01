using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeVehicleAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeVehicleAssignment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlateNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Vin = table.Column<string>(type: "nvarchar(17)", maxLength: 17, nullable: true),
                    Make = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: true),
                    RegistrationExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InsuranceExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OdometerAtAssignment = table.Column<decimal>(type: "decimal(12,1)", precision: 12, scale: 1, nullable: false),
                    ReturnedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OdometerAtReturn = table.Column<decimal>(type: "decimal(12,1)", precision: 12, scale: 1, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeVehicleAssignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeVehicleAssignment_Employee_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employee",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVehicleAssignment_EmployeeId",
                table: "EmployeeVehicleAssignment",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVehicleAssignment_TenantId",
                table: "EmployeeVehicleAssignment",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVehicleAssignment_TenantId_EmployeeId",
                table: "EmployeeVehicleAssignment",
                columns: new[] { "TenantId", "EmployeeId" },
                unique: true,
                filter: "[ReturnedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVehicleAssignment_TenantId_EmployeeId_AssignedAt",
                table: "EmployeeVehicleAssignment",
                columns: new[] { "TenantId", "EmployeeId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVehicleAssignment_TenantId_PlateNumber",
                table: "EmployeeVehicleAssignment",
                columns: new[] { "TenantId", "PlateNumber" },
                unique: true,
                filter: "[ReturnedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployeeVehicleAssignment");
        }
    }
}
