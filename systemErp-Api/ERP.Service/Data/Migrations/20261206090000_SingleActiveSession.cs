using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// الدخول من جهاز واحد: معرّف الجلسة النشطة لكل مستخدم، وسياسة المنشأة (فارغة = سياسة المنصة الافتراضية).
    /// عمودان يقبلان الفراغ بلا قيمة افتراضية: لا يغيّر سلوك أي منشأة قائمة حتى تفعّل السياسة.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261206090000_SingleActiveSession")]
    public partial class SingleActiveSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(name: "ActiveSessionId", table: "User", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<bool>(name: "SingleSessionPerUser", table: "Tenant", type: "bit", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ActiveSessionId", table: "User");
            migrationBuilder.DropColumn(name: "SingleSessionPerUser", table: "Tenant");
        }
    }
}
