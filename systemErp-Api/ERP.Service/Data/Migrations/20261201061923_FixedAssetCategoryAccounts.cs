using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// حسابا فئة الأصل الثابت (LinkedEntityType = FixedAssetAccount): مجمع إهلاك واحد ومصروف إهلاك واحد لكل فئة في المنشأة.
    /// الوسم جديد فلا بيانات قائمة به؛ ومع ذلك يُفك ربط أي تكرار (يبقى الأقدم مرتبطاً) قبل الفهرس، دون حذف حساب أو مساس برصيد أو قيد.
    /// </summary>
    public partial class FixedAssetCategoryAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
WITH ranked AS (
    SELECT [LinkedEntityType], [LinkedEntityId],
           ROW_NUMBER() OVER (PARTITION BY [TenantId], [LinkedEntityId], [Type] ORDER BY [CreatedAt], [Id]) AS rn
    FROM [Account]
    WHERE [LinkedEntityType] = N'FixedAssetAccount' AND [Type] IN (N'Asset', N'Expense')
)
UPDATE ranked SET [LinkedEntityType] = N'General', [LinkedEntityId] = NULL WHERE rn > 1;");

            // مجموعات الأصول الثابتة رئيسية في القوالب المزروعة (DefaultAccounts.FixedAssetGroups): الأصول الثابتة المادية ومجمع الإهلاك
            // ومصروف الإهلاك. حسابات المنشآت القائمة لا تُمس (تتحول عند أول فئة ما لم تكن مستخدمة مباشرة).
            migrationBuilder.Sql(@"
UPDATE [ChartTemplateAccount] SET [IsGroup] = 1
WHERE [Code] IN (N'121', N'122', N'523') AND [IsGroup] = 0;");

            migrationBuilder.CreateIndex(
                name: "IX_Account_FixedAssetCategory_Accumulated",
                table: "Account",
                columns: new[] { "TenantId", "LinkedEntityId" },
                unique: true,
                filter: "[LinkedEntityType] = N'FixedAssetAccount' AND [Type] = N'Asset'");

            migrationBuilder.CreateIndex(
                name: "IX_Account_FixedAssetCategory_Expense",
                table: "Account",
                columns: new[] { "TenantId", "LinkedEntityId" },
                unique: true,
                filter: "[LinkedEntityType] = N'FixedAssetAccount' AND [Type] = N'Expense'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Account_FixedAssetCategory_Accumulated",
                table: "Account");

            migrationBuilder.DropIndex(
                name: "IX_Account_FixedAssetCategory_Expense",
                table: "Account");
        }
    }
}
