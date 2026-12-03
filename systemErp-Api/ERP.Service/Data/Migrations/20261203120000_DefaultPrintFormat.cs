using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// مقاس الطباعة الافتراضي للمنشأة (<c>AccountingSettings.DefaultPrintFormat</c>): a4 للقائم، فلا يتغير شيء حتى تختار المنشأة
    /// الطابعة الحرارية من الإعدادات.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261203120000_DefaultPrintFormat")]
    public partial class DefaultPrintFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DefaultPrintFormat",
                table: "AccountingSettings",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "a4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "DefaultPrintFormat", table: "AccountingSettings");
        }
    }
}
