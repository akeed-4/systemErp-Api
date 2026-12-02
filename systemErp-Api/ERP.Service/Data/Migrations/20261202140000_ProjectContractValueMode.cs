using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

/// <summary>
/// مصدر قيمة العقد على المشروع (<c>ContractValueMode</c>: items = إجمالي البنود، manual = قيمة يدوية صريحة) وسبب القيمة اليدوية.
/// المشاريع القائمة: «من البنود» إن لم تكن لها بنود أو طابقت قيمتها إجمالي بنودها، وإلا «يدوية» بسبب توضيحي،
/// فلا تتغير قيمة عقد قائمة بهذه الهجرة.
/// </summary>
[DbContext(typeof(ErpDbContext))]
[Migration("20261202140000_ProjectContractValueMode")]
public partial class ProjectContractValueMode : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "ContractValueMode", table: "Project", type: "nvarchar(16)", maxLength: 16, nullable: false, defaultValue: "items");
        migrationBuilder.AddColumn<string>(name: "ContractValueOverrideReason", table: "Project", type: "nvarchar(500)", maxLength: 500, nullable: true);

        migrationBuilder.Sql(@"
UPDATE p SET p.ContractValueMode = N'manual',
             p.ContractValueOverrideReason = N'قيمة العقد المسجلة قبل ربطها ببنود جدول الكميات'
FROM [Project] p
JOIN (SELECT ProjectId, SUM(ContractAmount) AS Total FROM [ProjectItem] WHERE IsActive = 1 GROUP BY ProjectId) i ON i.ProjectId = p.Id
WHERE ABS(p.ContractValue - i.Total) >= 0.005;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ContractValueOverrideReason", table: "Project");
        migrationBuilder.DropColumn(name: "ContractValueMode", table: "Project");
    }
}
