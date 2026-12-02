using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

/// <summary>
/// دورة المستخلص: إصدار ← اعتماد (بلا مراجعة، والاعتماد إلزامي)، ولا يعتمد المستخلصَ منشئُه ولا مُصدِره إلا المالك.
/// <list type="bullet">
/// <item>منشئ المستخلص <c>CreatedByUserId</c>؛ القائمة تأخذ مُصدِرها (أقرب ما يُعرف عن منشئها).</item>
/// <item>إصدارات الإعدادات القائمة لا تُعدَّل (سجل تاريخي)؛ الخادم يتجاهل حقلي المراجعة والاعتماد فيها ويحفظ الجديدة ثابتة.</item>
/// <item>المستخلصات «قيد المراجعة» تبقى كما هي وتُعتمد مباشرة (الخادم يعاملها منتظرة اعتماد).</item>
/// </list>
/// </summary>
[DbContext(typeof(ErpDbContext))]
[Migration("20261202160000_CertificateIssueApproveFlow")]
public partial class CertificateIssueApproveFlow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "CreatedByUserId", table: "ProgressCertificate", type: "uniqueidentifier", nullable: true);
        migrationBuilder.Sql("UPDATE [ProgressCertificate] SET CreatedByUserId = SubmittedByUserId WHERE CreatedByUserId IS NULL;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CreatedByUserId", table: "ProgressCertificate");
    }
}
