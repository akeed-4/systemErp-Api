namespace ERP.Service.Data;

/// <summary>
/// SQL ترحيل مراجع الحسابات من الرمز إلى المعرّف (docs/accountid-migration). داخل المنشأة نفسها فقط، ولا يمس إلا عمود المعرّف الفارغ،
/// فلا يتغير رصيد ولا مبلغ ولا تاريخ ولا يُنشأ قيد. ما لا يُحل يُسجَّل في AccountRefMigrationIssue ولا يُخمَّن.
/// يُستخدم في الهجرة (بقائمة مجمّدة) وفي فحص السلامة (بالسجل الحي).
/// </summary>
public static class AccountReferenceSql
{
    private static string Q(string name) => "[" + name.Replace("]", "]]") + "]";

    /// <summary>يملأ المعرّف الفارغ من حساب المنشأة نفسها الذي رمزه مطابق. tenant = null لكل المنشآت.</summary>
    public static string Backfill(string table, string codeColumn, string idColumn, bool forTenant = false) => $@"
UPDATE t SET t.{Q(idColumn)} = a.[Id]
FROM {Q(table)} t INNER JOIN [Account] a ON a.[TenantId] = t.[TenantId] AND a.[Code] = t.{Q(codeColumn)}
WHERE t.{Q(idColumn)} IS NULL AND t.{Q(codeColumn)} IS NOT NULL AND t.{Q(codeColumn)} <> N''{(forTenant ? " AND t.[TenantId] = @tenant" : "")};";

    /// <summary>
    /// يسجّل ما بقي بلا معرّف وله رمز (not_found)، ومراجع الربط التي معرّفها يشير لحساب رمزه الحالي غير المحفوظ (mismatch).
    /// اللقطات التاريخية (سطر القيد) لا تُعد mismatch.
    /// </summary>
    public static string CollectIssues(string table, string codeColumn, string idColumn, bool snapshot, bool forTenant = false)
    {
        var tenant = forTenant ? " AND t.[TenantId] = @tenant" : "";
        var sql = $@"
INSERT INTO [AccountRefMigrationIssue] ([Id],[TenantId],[CreatedAt],[TableName],[CodeColumn],[IdColumn],[RowId],[AccountCode],[Reason])
SELECT NEWID(), t.[TenantId], SYSUTCDATETIME(), N'{table}', N'{codeColumn}', N'{idColumn}', t.[Id], t.{Q(codeColumn)}, N'not_found'
FROM {Q(table)} t
WHERE t.{Q(idColumn)} IS NULL AND t.{Q(codeColumn)} IS NOT NULL AND t.{Q(codeColumn)} <> N''{tenant};";
        if (!snapshot)
            sql += $@"
INSERT INTO [AccountRefMigrationIssue] ([Id],[TenantId],[CreatedAt],[TableName],[CodeColumn],[IdColumn],[RowId],[AccountCode],[Reason])
SELECT NEWID(), t.[TenantId], SYSUTCDATETIME(), N'{table}', N'{codeColumn}', N'{idColumn}', t.[Id], ISNULL(t.{Q(codeColumn)}, N''), N'mismatch'
FROM {Q(table)} t INNER JOIN [Account] a ON a.[TenantId] = t.[TenantId] AND a.[Id] = t.{Q(idColumn)}
WHERE ISNULL(t.{Q(codeColumn)}, N'') <> a.[Code]{tenant};";
        return sql;
    }

    /// <summary>يمسح سجلات المشاكل قبل إعادة بنائها (لمنشأة أو للكل).</summary>
    public static string ClearIssues(bool forTenant = false)
        => forTenant ? "DELETE FROM [AccountRefMigrationIssue] WHERE [TenantId] = @tenant;" : "DELETE FROM [AccountRefMigrationIssue];";
}
