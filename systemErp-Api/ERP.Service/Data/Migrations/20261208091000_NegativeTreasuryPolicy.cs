using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// AUD-05: سياسة الرصيد السالب للخزينة (AccountingSettings.NegativeTreasuryPolicy). الافتراضي منع الصناديق النقدية من النزول تحت الصفر.
    /// المنشأة التي في أحد صناديقها (تحت مجموعة الصناديق 111) رصيد سالب الآن تبقى «allow» كما كانت حتى تُراجَع أرصدتها، فلا يتوقف صرفها فجأة.
    /// لا يمس أي قيد أو رصيد قائم.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261208091000_NegativeTreasuryPolicy")]
    public partial class NegativeTreasuryPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NegativeTreasuryPolicy", table: "AccountingSettings", type: "nvarchar(24)", maxLength: 24, nullable: false,
                defaultValue: "prohibit_cash_boxes");

            migrationBuilder.Sql(@"
WITH cash AS (
    SELECT a.TenantId, a.Code FROM Account a WHERE a.Code = N'111'
    UNION ALL
    SELECT a.TenantId, a.Code FROM Account a JOIN cash c ON a.TenantId = c.TenantId AND a.ParentCode = c.Code
)
UPDATE s SET NegativeTreasuryPolicy = N'allow'
FROM AccountingSettings s
WHERE EXISTS (
    SELECT 1 FROM cash c JOIN Account a ON a.TenantId = c.TenantId AND a.Code = c.Code
    WHERE c.TenantId = s.TenantId AND a.Balance < -0.005);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NegativeTreasuryPolicy", table: "AccountingSettings");
        }
    }
}
