using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeComplianceExpiryFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DrivingLicenseExpiryDate",
                table: "Employee",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DrivingLicenseNumber",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaritalStatus",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MedicalInsuranceExpiryDate",
                table: "Employee",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedicalInsuranceNumber",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MedicalInsuranceProvider",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkLocation",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WorkPermitExpiryDate",
                table: "Employee",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkPermitNumber",
                table: "Employee",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DrivingLicenseExpiryDate",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "DrivingLicenseNumber",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "MaritalStatus",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "MedicalInsuranceExpiryDate",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "MedicalInsuranceNumber",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "MedicalInsuranceProvider",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "WorkLocation",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "WorkPermitExpiryDate",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "WorkPermitNumber",
                table: "Employee");
        }
    }
}
