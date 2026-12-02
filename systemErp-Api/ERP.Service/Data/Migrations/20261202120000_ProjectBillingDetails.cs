using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

/// <summary>
/// بيانات الفوترة والطباعة على المشروع (نموذج فاتورة العميل وملخص نسب الإنجاز): بنك التحصيل، رقم المورد لدى العميل، المنطقة،
/// الموقّعون وأدوار اعتماد العميل. أعمدة اختيارية فالمشاريع القائمة كما هي.
/// </summary>
[DbContext(typeof(ErpDbContext))]
[Migration("20261202120000_ProjectBillingDetails")]
public partial class ProjectBillingDetails : Migration
{
    private static readonly (string Name, int Max)[] TextColumns =
    {
        ("CustomerVendorNumber", 100), ("BillingZone", 50), ("SignatoryName", 200), ("SignatoryTitle", 100),
        ("PreparerName", 200), ("PreparerTitle", 100), ("ClientApprovalRoles", 500),
    };

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "BillingBankId", table: "Project", type: "uniqueidentifier", nullable: true);
        foreach (var (name, max) in TextColumns)
            migrationBuilder.AddColumn<string>(name: name, table: "Project", type: $"nvarchar({max})", maxLength: max, nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var (name, _) in TextColumns)
            migrationBuilder.DropColumn(name: name, table: "Project");
        migrationBuilder.DropColumn(name: "BillingBankId", table: "Project");
    }
}
