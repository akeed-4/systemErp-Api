using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations;

/// <summary>
/// «الأصول الثابتة المادية» (121) و«مجمع الإهلاك» تحت الأصول (122) لم يعودا من الشجرة الافتراضية: فئات الأصول تُعرَّف تحت «الأصول الثابتة» (12)
/// مباشرة، ومجمع إهلاك كل فئة ومصروف إهلاكها تحت مجموعتي «مجمع الإهلاك» (الخصوم) و«الإهلاكات» (المصروفات) — FixedAssetAccounts.
/// <list type="bullet">
/// <item>القوالب: يُحذف الصفان 121 و122 من كل القوالب المحفوظة، وما تحتهما (إن وُجد) ينتقل تحت 12. فلا يُنشآن لمنشأة جديدة.</item>
/// <item>المنشآت القائمة: يُحذف 121/122 الفارغ فقط (حساب نظام بلا فروع ولا قيود ولا أصول ولا حسابات مرتبطة به ولا طريقة دفع)،
/// ومعه ربط مفتاحه. حذف يرفضه مفتاح أجنبي (حساب مستخدم في الإعدادات أو مستند) يُتخطى فيبقى الحساب. ما عليه بيانات يبقى كما هو بأرصدته.</item>
/// </list>
/// لا تغيير في البنية (بيانات فقط)، فلقطة النموذج لا تتغير.
/// </summary>
[DbContext(typeof(ErpDbContext))]
[Migration("20261203090000_RemoveLegacyFixedAssetGroups")]
public partial class RemoveLegacyFixedAssetGroups : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
UPDATE [ChartTemplateAccount] SET [ParentCode] = N'12' WHERE [ParentCode] IN (N'121', N'122');
DELETE FROM [ChartTemplateAccount] WHERE [Code] IN (N'121', N'122');");

        migrationBuilder.Sql(@"
DECLARE @ids TABLE ([Id] uniqueidentifier);
INSERT INTO @ids ([Id])
SELECT a.[Id] FROM [Account] a
WHERE a.[Code] IN (N'121', N'122') AND a.[IsSystem] = 1
  AND NOT EXISTS (SELECT 1 FROM [Account] c WHERE c.[TenantId] = a.[TenantId] AND (c.[ParentCode] = a.[Code] OR c.[ParentAccountId] = a.[Id]))
  AND NOT EXISTS (SELECT 1 FROM [Account] l WHERE l.[LinkedEntityId] = a.[Id])
  AND NOT EXISTS (SELECT 1 FROM [JournalEntryLine] j WHERE j.[AccountId] = a.[Id] OR (j.[TenantId] = a.[TenantId] AND j.[AccountCode] = a.[Code]))
  AND NOT EXISTS (SELECT 1 FROM [FixedAsset] f WHERE f.[AssetAccountId] = a.[Id] OR f.[AccumulatedDepreciationAccountId] = a.[Id] OR f.[DepreciationExpenseAccountId] = a.[Id])
  AND NOT EXISTS (SELECT 1 FROM [PaymentMethodItem] p WHERE p.[LinkedAccountId] = a.[Id] OR (p.[TenantId] = a.[TenantId] AND p.[LinkedAccountCode] = a.[Code]));

DECLARE @id uniqueidentifier;
DECLARE legacy_groups CURSOR LOCAL FAST_FORWARD FOR SELECT [Id] FROM @ids;
OPEN legacy_groups;
FETCH NEXT FROM legacy_groups INTO @id;
WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        DELETE FROM [Account] WHERE [Id] = @id;
        DELETE FROM [AccountBinding] WHERE [AccountId] = @id;
    END TRY
    BEGIN CATCH
        -- مستخدم في مرجع آخر (مفتاح أجنبي مقيّد): يبقى كما هو
    END CATCH
    FETCH NEXT FROM legacy_groups INTO @id;
END
CLOSE legacy_groups;
DEALLOCATE legacy_groups;");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // الحسابات المحذوفة كانت فارغة؛ لا تُستعاد (الإنشاء الآلي لها أُلغي عمداً).
    }
}
