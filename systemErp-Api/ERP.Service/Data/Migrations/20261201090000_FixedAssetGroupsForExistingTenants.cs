using ERP.Service.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Service.Data.Migrations
{
    /// <summary>
    /// مجموعات الأصول الثابتة (DefaultAccounts.FixedAssetGroups) في كل المنشآت القائمة كما في التأسيس الجديد:
    /// <list type="bullet">
    /// <item>ينشئ الناقص من الأصول الثابتة (12) والأصول الثابتة المادية (121) ومجمع الإهلاك (122) ومصروف الإهلاك (523) رئيسياً تحت أبيه
    /// (1 أو 12 أو 52 بحسابه المربوط أو رمزه الافتراضي)، ويربطه بمفتاحه System.{الرمز} كما يفعل DefaultAccounts.EnsureAsync.</item>
    /// <item>يحوّل 121 و122 و523 الموجودة حسابات حركة إلى رئيسية بشروط IAccountService.CanHoldSubAccountsAsync نفسها: لها أبناء،
    /// أو لا قيود عليها ولا أصول ثابتة تستخدمها ولا طريقة دفع مربوطة بها ولا دور في إعدادات الحسابات. المستخدم مباشرة يبقى حساب حركة.</item>
    /// </list>
    /// لا يمس رصيداً ولا قيداً ولا رمزاً قائماً، ولا ينشئ حسابي إهلاك الفئات (زر «إنشاء الناقص» / FixedAssetAccounts.EnsureAllAsync).
    /// بيانات فقط، بلا تغيير في المخطط.
    /// </summary>
    [DbContext(typeof(ErpDbContext))]
    [Migration("20261201090000_FixedAssetGroupsForExistingTenants")]
    public partial class FixedAssetGroupsForExistingTenants : Migration
    {
        /// <summary>
        /// حساب النظام في كل منشأة: المربوط بمفتاحه System.{الرمز}، وإلا الحساب بالرمز الافتراضي ما لم يكن مربوطاً بمفتاح نظام آخر
        /// (منطق SystemAccounts/DefaultAccounts.EnsureAsync).
        /// </summary>
        private const string Resolved = @"R AS (
    SELECT b.TenantId, SUBSTRING(b.SemanticKey, 8, 100) AS DefaultCode, b.AccountId
    FROM [AccountBinding] b JOIN [Account] a ON a.Id = b.AccountId AND a.TenantId = b.TenantId
    WHERE b.SemanticKey IN (N'System.1', N'System.12', N'System.121', N'System.122', N'System.52', N'System.523')
    UNION ALL
    SELECT a.TenantId, a.Code, a.Id
    FROM [Account] a
    WHERE a.Code IN (N'1', N'12', N'121', N'122', N'52', N'523')
      AND NOT EXISTS (SELECT 1 FROM [AccountBinding] b WHERE b.TenantId = a.TenantId AND b.SemanticKey = N'System.' + a.Code)
      AND NOT EXISTS (SELECT 1 FROM [AccountBinding] b WHERE b.AccountId = a.Id AND b.SemanticKey LIKE N'System.%')
)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
SET NOCOUNT ON;

CREATE TABLE #Seed (Ord int, Code nvarchar(10), Parent nvarchar(10), NameAr nvarchar(100), NameEn nvarchar(100),
                    [Type] nvarchar(20), IsDebit bit, Section nvarchar(50));
INSERT INTO #Seed VALUES
    (1, N'12',  N'1',  N'الأصول الثابتة',             N'Fixed Assets',             N'Asset',   1, N'NonCurrentAsset'),
    (2, N'121', N'12', N'الأصول الثابتة المادية',     N'Tangible Fixed Assets',    N'Asset',   1, NULL),
    (3, N'122', N'12', N'مجمع الإهلاك',               N'Accumulated Depreciation', N'Asset',   0, NULL),
    (4, N'523', N'52', N'مصروف إهلاك الأصول الثابتة', N'Depreciation Expense',     N'Expense', 1, NULL);

-- 1) الناقص بالترتيب (12 قبل 121 و122) تحت أبيه إن وُجد، والرمز الافتراضي غير مشغول
DECLARE @ord int = 1;
WHILE @ord <= 4
BEGIN
    ;WITH {Resolved}
    INSERT INTO [Account] (Id, TenantId, Code, NameAr, NameEn, [Type], ParentCode, ParentAccountId, [Level], Balance, IsDebitNature,
                           IsSystem, IsGroup, Currency, CostCenterPolicy, StatementSection, IsActive, CreatedAt)
    SELECT NEWID(), p.TenantId, s.Code, s.NameAr, s.NameEn, s.[Type], p.Code, p.Id, p.[Level] + 1, 0, s.IsDebit,
           1, 1,
           COALESCE((SELECT TOP 1 c.Code FROM [Currency] c WHERE c.TenantId = p.TenantId AND c.IsBaseCurrency = 1), p.Currency, N'SAR'),
           N'Optional', s.Section, 1, SYSUTCDATETIME()
    FROM #Seed s
    JOIN R pr ON pr.DefaultCode = s.Parent
    JOIN [Account] p ON p.Id = pr.AccountId
    WHERE s.Ord = @ord
      AND NOT EXISTS (SELECT 1 FROM R x WHERE x.TenantId = p.TenantId AND x.DefaultCode = s.Code)
      AND NOT EXISTS (SELECT 1 FROM [Account] x WHERE x.TenantId = p.TenantId AND x.Code = s.Code);
    SET @ord += 1;
END;

-- 2) ربط الموجود والمُنشأ بمفتاحه الثابت (يبقى معروفاً بعد إعادة الترقيم)
;WITH {Resolved}
INSERT INTO [AccountBinding] (Id, TenantId, SemanticKey, AccountId, CreatedAt)
SELECT NEWID(), r.TenantId, N'System.' + r.DefaultCode, r.AccountId, SYSUTCDATETIME()
FROM R r
WHERE r.DefaultCode IN (N'12', N'121', N'122', N'523')
  AND NOT EXISTS (SELECT 1 FROM [AccountBinding] b WHERE b.TenantId = r.TenantId AND b.SemanticKey = N'System.' + r.DefaultCode);

-- 3) أدوار إعدادات الحسابات (كل أعمدة *AccountCode الموجودة فعلاً)
CREATE TABLE #SettingCodes (TenantId uniqueidentifier, Code nvarchar(450));
DECLARE @sql nvarchar(max);
SELECT @sql = COALESCE(@sql + N' UNION ALL ', N'')
    + N'SELECT TenantId, CAST(' + QUOTENAME(c.name) + N' AS nvarchar(450)) FROM [AccountingSettings] WHERE ' + QUOTENAME(c.name) + N' IS NOT NULL'
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'[AccountingSettings]') AND c.name LIKE N'%AccountCode';
IF @sql IS NOT NULL EXEC (N'INSERT INTO #SettingCodes (TenantId, Code) ' + @sql);

-- 4) 121 و122 و523 رئيسية ما لم تكن مستخدمة مباشرة (شروط CanHoldSubAccountsAsync)
;WITH {Resolved}
UPDATE a SET a.IsGroup = 1, a.UpdatedAt = SYSUTCDATETIME()
FROM [Account] a
JOIN R r ON r.AccountId = a.Id
WHERE r.DefaultCode IN (N'121', N'122', N'523') AND a.IsGroup = 0
  AND (EXISTS (SELECT 1 FROM [Account] c WHERE c.TenantId = a.TenantId AND c.ParentCode = a.Code)
       OR (NOT EXISTS (SELECT 1 FROM [JournalEntryLine] l WHERE l.TenantId = a.TenantId AND (l.AccountId = a.Id OR l.AccountCode = a.Code))
           AND NOT EXISTS (SELECT 1 FROM [FixedAsset] f WHERE f.AssetAccountId = a.Id OR f.AccumulatedDepreciationAccountId = a.Id OR f.DepreciationExpenseAccountId = a.Id)
           AND NOT EXISTS (SELECT 1 FROM [PaymentMethodItem] p WHERE p.TenantId = a.TenantId AND p.LinkedAccountCode = a.Code)
           AND NOT EXISTS (SELECT 1 FROM #SettingCodes s WHERE s.TenantId = a.TenantId AND s.Code = a.Code)));

DROP TABLE #SettingCodes;
DROP TABLE #Seed;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // بيانات فقط: لا يُحذف حساب ولا يُعاد حساب رئيسي إلى حركة (قد تكون تحته فئات أو قيود بعد الترحيل)
        }
    }
}
