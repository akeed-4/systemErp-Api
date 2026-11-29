using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// المرحلتان 5 و8 (docs/accountid-migration): تصنيف القوائم المستقل عن الرمز (Account.StatementSection) مع ترحيله الأولي من البادئات،
    /// وسجل نقل الحسابات (AccountMoveLog). لا يمس رصيداً ولا قيداً.
    /// </summary>
    public partial class AccountClassificationAndMoves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StatementSection",
                table: "Account",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AccountMoveLog",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OldParentAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NewParentAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OldCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NewCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Changes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AccountsRenumbered = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MovedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountMoveLog", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountMoveLog_TenantId",
                table: "AccountMoveLog",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountMoveLog_TenantId_AccountId",
                table: "AccountMoveLog",
                columns: new[] { "TenantId", "AccountId" });

            // التصنيف المستقل يُرحَّل مرة واحدة من قواعد البادئات السابقة (12 أصول غير متداولة، 22 التزامات طويلة الأجل، 51 تكلفة مبيعات،
            // 52 مصروفات تشغيلية) على الحسابات التي تطابقها اليوم، فتبقى القوائم كما هي؛ وبعدها يُقرأ التصنيف من الحساب لا من رمزه.
            migrationBuilder.Sql(@"
UPDATE [Account] SET [StatementSection] = N'NonCurrentAsset' WHERE [StatementSection] IS NULL AND [Type] = N'Asset' AND [Code] LIKE N'12%';
UPDATE [Account] SET [StatementSection] = N'NonCurrentLiability' WHERE [StatementSection] IS NULL AND [Type] = N'Liability' AND [Code] LIKE N'22%';
UPDATE [Account] SET [StatementSection] = N'CostOfSales' WHERE [StatementSection] IS NULL AND [Type] = N'Expense' AND [Code] LIKE N'51%';
UPDATE [Account] SET [StatementSection] = N'OperatingExpense' WHERE [StatementSection] IS NULL AND [Type] = N'Expense' AND [Code] LIKE N'52%';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountMoveLog");

            migrationBuilder.DropColumn(
                name: "StatementSection",
                table: "Account");
        }
    }
}
