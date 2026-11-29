using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// حسابات النظام بمعرّفها (docs/accountid-migration، المرحلة 4): لكل منشأة، كل حساب يحمل رمزاً من الشجرة الافتراضية يُربط بمفتاحه الثابت
    /// System.{الرمز} في AccountBinding (إن لم يُربط)، فتعرفه الخدمات بعد نقله أو إعادة ترقيمه. لا يمس حساباً ولا رصيداً ولا قيداً.
    /// القائمة مجمّدة كما كانت الشجرة الافتراضية عند الهجرة.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261129090000_SystemAccountBindings")]
    public partial class SystemAccountBindings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
INSERT INTO [AccountBinding] ([Id],[TenantId],[CreatedAt],[SemanticKey],[AccountId])
SELECT NEWID(), a.[TenantId], SYSUTCDATETIME(), N'System.' + a.[Code], a.[Id]
FROM [Account] a
WHERE a.[Code] IN (N'1', N'11', N'110', N'111', N'1111', N'1101', N'1102', N'112', N'113', N'1131', N'114', N'1141', N'1142', N'1143', N'1144', N'1145', N'115', N'116', N'117', N'118', N'119', N'12', N'121', N'122', N'2', N'21', N'211', N'212', N'213', N'217', N'214', N'215', N'216', N'3', N'31', N'32', N'33', N'4', N'41', N'411', N'412', N'413', N'42', N'421', N'422', N'423', N'424', N'5', N'51', N'511', N'512', N'513', N'514', N'515', N'516', N'517', N'52', N'521', N'522', N'523', N'524', N'525', N'526', N'527', N'528', N'529', N'530', N'531', N'532')
  AND NOT EXISTS (SELECT 1 FROM [AccountBinding] b WHERE b.[TenantId] = a.[TenantId] AND b.[SemanticKey] = N'System.' + a.[Code]);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [AccountBinding] WHERE [SemanticKey] LIKE N'System.%';");
        }
    }
}
