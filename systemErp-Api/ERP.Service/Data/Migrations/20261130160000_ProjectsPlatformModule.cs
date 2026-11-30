using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>Adds the standalone projects module to the shared platform module catalog.</summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261130160000_ProjectsPlatformModule")]
    public sealed class ProjectsPlatformModule : Migration
    {
        private static readonly string[] Columns =
        {
            "Key", "DescriptionAr", "DescriptionEn", "Icon", "IsActive", "NameAr", "NameEn", "Number", "SortOrder",
        };
        private static readonly string[] ColumnTypes =
        {
            "nvarchar(64)", "nvarchar(max)", "nvarchar(max)", "nvarchar(max)", "bit", "nvarchar(200)", "nvarchar(200)", "int", "int",
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "PlatformModuleDefinition",
                columns: Columns,
                columnTypes: ColumnTypes,
                values: new object[]
                {
                    "projects",
                    "إدارة المشاريع والبنود والمستخلصات والدفعات والفواتير والتحصيلات ضمن مساحة مستقلة.",
                    "Manage projects, items, certificates, advances, invoices and collections in a dedicated workspace.",
                    "work", true, "إدارة المشاريع", "Project Management", 10, 10,
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "PlatformModuleDefinition",
                keyColumn: "Key",
                keyColumnType: "nvarchar(64)",
                keyValue: "projects");
        }
    }
}
