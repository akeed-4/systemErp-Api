using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeDirectManager : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ManagerEmployeeId",
                table: "Employee",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Employee_ManagerEmployeeId",
                table: "Employee",
                column: "ManagerEmployeeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Employee_Employee_ManagerEmployeeId",
                table: "Employee",
                column: "ManagerEmployeeId",
                principalTable: "Employee",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Employee_Employee_ManagerEmployeeId",
                table: "Employee");

            migrationBuilder.DropIndex(
                name: "IX_Employee_ManagerEmployeeId",
                table: "Employee");

            migrationBuilder.DropColumn(
                name: "ManagerEmployeeId",
                table: "Employee");
        }
    }
}
