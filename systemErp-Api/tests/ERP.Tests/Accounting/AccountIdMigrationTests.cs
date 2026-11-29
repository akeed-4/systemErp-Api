using ERP.Core.Models.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ERP.Tests;

/// <summary>
/// التحول إلى AccountId (docs/accountid-migration، المرحلتان 1أ و1ب): المخطط (عمود معرّف وعلاقة مركبة لكل مرجع في السجل المركزي)،
/// وترحيل البيانات على قاعدة فيها مراجع بالرمز قبل الهجرة: يُحل كل رمز إلى حساب المنشأة نفسها، واليتيم يُسجَّل ولا يُخمَّن،
/// ولا يتغير رصيد ولا مبلغ ولا عدد قيود، وإعادة الهجرة لا تكرر شيئاً.
/// </summary>
public class AccountIdMigrationTests
{
    private const string Before = "20261128180000_InvoiceDeliveryDeferred";
    private const string Target = "20261129070503_AccountIdBackfill";

    private static ErpDbContext ModelOnly() => new(new DbContextOptionsBuilder<ErpDbContext>()
        .UseSqlServer("Server=.;Database=x;Trusted_Connection=True;TrustServerCertificate=True;").Options, new TenantContext());

    [Fact]
    public void Every_registered_reference_has_a_composite_tenant_foreign_key_to_account()
    {
        using var ctx = ModelOnly();
        var account = ctx.Model.FindEntityType(typeof(Account))!;
        Assert.Contains(account.GetKeys(), k => k.Properties.Select(p => p.Name).SequenceEqual(new[] { "TenantId", "Id" }));

        var checkedTypes = 0;
        foreach (var reference in AccountReferences.All)
        {
            var types = ctx.Model.GetEntityTypes().Where(t => reference.Entity.IsAssignableFrom(t.ClrType) && !t.ClrType.IsAbstract).ToList();
            Assert.True(types.Count > 0, $"{reference.Entity.Name} غير مربوط بالنموذج");
            foreach (var type in types)
            {
                Assert.NotNull(type.FindProperty(reference.CodeProperty));
                var id = type.FindProperty(reference.IdProperty);
                Assert.True(id != null && id.ClrType == typeof(Guid?), $"{type.ClrType.Name}.{reference.IdProperty}");
                var fk = type.GetForeignKeys().SingleOrDefault(f => f.Properties.Select(p => p.Name).SequenceEqual(new[] { "TenantId", reference.IdProperty }));
                Assert.True(fk != null, $"{type.ClrType.Name}.{reference.IdProperty} بلا علاقة مركبة");
                Assert.Equal(typeof(Account), fk!.PrincipalEntityType.ClrType);
                Assert.Equal(new[] { "TenantId", "Id" }, fk.PrincipalKey.Properties.Select(p => p.Name));
                Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
                checkedTypes++;
            }
        }
        Assert.True(checkedTypes >= AccountReferences.All.Count);
    }

    /// <summary>كل حقل نصي يحمل رمز حساب على كيان مُخزَّن مسجَّل في السجل المركزي (لا مرجع حساب جديد بالرمز وحده).</summary>
    [Fact]
    public void Every_account_code_field_is_registered_with_its_account_id()
    {
        using var ctx = ModelOnly();
        var registered = new HashSet<(Type, string)>();
        foreach (var r in AccountReferences.All)
            foreach (var t in ctx.Model.GetEntityTypes().Where(t => r.Entity.IsAssignableFrom(t.ClrType)))
                registered.Add((t.ClrType, r.CodeProperty));

        var offenders = ctx.Model.GetEntityTypes()
            .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType) && t.ClrType != typeof(AccountRefMigrationIssue))
            .SelectMany(t => t.GetProperties().Where(p => p.ClrType == typeof(string)
                    && (p.Name.EndsWith("AccountCode") || p.Name.EndsWith("Account") || (t.ClrType == typeof(Account) && p.Name == "ParentCode")))
                .Select(p => (t.ClrType, p.Name)))
            .Where(x => !registered.Contains(x))
            .Select(x => $"{x.Item1.Name}.{x.Item2}")
            .ToList();
        Assert.Empty(offenders);
    }

    [Fact]
    public async Task Backfill_resolves_codes_within_the_same_tenant_and_reports_orphans_without_touching_amounts()
    {
        var baseConn = Environment.GetEnvironmentVariable("ERP_TEST_CONNECTION")
            ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True;";
        var connection = $"{baseConn.TrimEnd(';')};Database=ErpAccIdMig_{Guid.NewGuid():N};MultipleActiveResultSets=true";
        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlServer(connection, sql => sql.MigrationsAssembly(typeof(ErpDbContext).Assembly.FullName)).Options;

        await using var db = new ErpDbContext(options, new TenantContext());
        try
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(Before);

            Guid a = Guid.NewGuid(), b = Guid.NewGuid();
            Guid aRoot = Guid.NewGuid(), aCash = Guid.NewGuid(), aSales = Guid.NewGuid(), bCash = Guid.NewGuid(), bOnly = Guid.NewGuid();
            Guid entry = Guid.NewGuid(), l1 = Guid.NewGuid(), l2 = Guid.NewGuid(), l3 = Guid.NewGuid(), bLine = Guid.NewGuid();
            Guid custOk = Guid.NewGuid(), custOrphan = Guid.NewGuid();

            await using (var sql = new SqlConnection(connection))
            {
                await sql.OpenAsync();
                // المنشأتان لهما الرمز 1101 نفسه؛ 7777 موجود في المنشأة ب فقط
                await InsertAsync(sql, "Account", new() { ["Id"] = aRoot, ["TenantId"] = a, ["Code"] = "1", ["Balance"] = 0m, ["IsGroup"] = true });
                await InsertAsync(sql, "Account", new() { ["Id"] = aCash, ["TenantId"] = a, ["Code"] = "1101", ["ParentCode"] = "1", ["Balance"] = 150.25m });
                await InsertAsync(sql, "Account", new() { ["Id"] = aSales, ["TenantId"] = a, ["Code"] = "4101", ["ParentCode"] = "4", ["Balance"] = -150.25m });
                await InsertAsync(sql, "Account", new() { ["Id"] = bCash, ["TenantId"] = b, ["Code"] = "1101", ["Balance"] = 99m });
                await InsertAsync(sql, "Account", new() { ["Id"] = bOnly, ["TenantId"] = b, ["Code"] = "7777", ["Balance"] = 0m });

                await InsertAsync(sql, "JournalEntry", new() { ["Id"] = entry, ["TenantId"] = a, ["Date"] = new DateTime(2025, 3, 1) });
                await InsertAsync(sql, "JournalEntryLine", new() { ["Id"] = l1, ["TenantId"] = a, ["JournalEntryId"] = entry, ["AccountCode"] = "1101", ["AccountName"] = "صندوق", ["Debit"] = 150.25m });
                await InsertAsync(sql, "JournalEntryLine", new() { ["Id"] = l2, ["TenantId"] = a, ["JournalEntryId"] = entry, ["AccountCode"] = "4101", ["AccountName"] = "مبيعات", ["Credit"] = 150.25m });
                // رمز يتيم في المنشأة أ (موجود في ب فقط): لا يُربط بحساب ب
                await InsertAsync(sql, "JournalEntryLine", new() { ["Id"] = l3, ["TenantId"] = a, ["JournalEntryId"] = entry, ["AccountCode"] = "7777", ["AccountName"] = "يتيم", ["Debit"] = 0m });
                await InsertAsync(sql, "JournalEntryLine", new() { ["Id"] = bLine, ["TenantId"] = b, ["JournalEntryId"] = entry, ["AccountCode"] = "1101", ["AccountName"] = "صندوق ب", ["Debit"] = 99m });

                await InsertAsync(sql, "Customer", new() { ["Id"] = custOk, ["TenantId"] = a, ["Code"] = "C1", ["AccountCode"] = "1101" });
                await InsertAsync(sql, "Customer", new() { ["Id"] = custOrphan, ["TenantId"] = a, ["Code"] = "C2", ["AccountCode"] = "9999" });
            }
            var before = await FingerprintAsync(connection);

            await migrator.MigrateAsync(Target);
            await AssertBackfilledAsync();
            Assert.Equal(before, await FingerprintAsync(connection));

            // إعادة الهجرة (رجوع ثم تطبيق) تعطي النتيجة نفسها بلا تكرار
            await migrator.MigrateAsync(Before);
            await migrator.MigrateAsync(Target);
            await AssertBackfilledAsync();
            Assert.Equal(before, await FingerprintAsync(connection));

            async Task AssertBackfilledAsync()
            {
                await using var sql = new SqlConnection(connection);
                await sql.OpenAsync();
                Assert.Equal(aCash, await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM JournalEntryLine WHERE Id=@id", l1));
                Assert.Equal(aSales, await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM JournalEntryLine WHERE Id=@id", l2));
                Assert.Null(await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM JournalEntryLine WHERE Id=@id", l3));
                Assert.Equal(bCash, await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM JournalEntryLine WHERE Id=@id", bLine));
                Assert.Equal(aRoot, await ScalarAsync<Guid?>(sql, "SELECT ParentAccountId FROM Account WHERE Id=@id", aCash));
                Assert.Null(await ScalarAsync<Guid?>(sql, "SELECT ParentAccountId FROM Account WHERE Id=@id", aSales));
                Assert.Equal(aCash, await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM Customer WHERE Id=@id", custOk));
                Assert.Null(await ScalarAsync<Guid?>(sql, "SELECT AccountId FROM Customer WHERE Id=@id", custOrphan));
                // السطر التاريخي يحتفظ برمزه واسمه
                Assert.Equal("1101", await ScalarAsync<string>(sql, "SELECT AccountCode FROM JournalEntryLine WHERE Id=@id", l1));
                Assert.Equal("صندوق", await ScalarAsync<string>(sql, "SELECT AccountName FROM JournalEntryLine WHERE Id=@id", l1));

                var issues = new List<(Guid Tenant, string Table, Guid Row, string Code, string Reason)>();
                await using (var cmd = new SqlCommand("SELECT TenantId, TableName, RowId, AccountCode, Reason FROM AccountRefMigrationIssue", sql))
                await using (var r = await cmd.ExecuteReaderAsync())
                    while (await r.ReadAsync()) issues.Add((r.GetGuid(0), r.GetString(1), r.GetGuid(2), r.GetString(3), r.GetString(4)));
                Assert.Equal(3, issues.Count);
                Assert.Contains((a, "JournalEntryLine", l3, "7777", "not_found"), issues);
                Assert.Contains((a, "Customer", custOrphan, "9999", "not_found"), issues);
                Assert.Contains((a, "Account", aSales, "4", "not_found"), issues);
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    /// <summary>بصمة المبالغ والأرصدة والتواريخ وعدد القيود: يجب ألا تتغير بالهجرة.</summary>
    private static async Task<string> FingerprintAsync(string connection)
    {
        await using var sql = new SqlConnection(connection);
        await sql.OpenAsync();
        var parts = new[]
        {
            await ScalarAsync<object>(sql, "SELECT CONCAT(COUNT(*), '|', SUM(Balance)) FROM Account", null),
            await ScalarAsync<object>(sql, "SELECT CONCAT(COUNT(*), '|', MIN(Date), '|', MAX(Date)) FROM JournalEntry", null),
            await ScalarAsync<object>(sql, "SELECT CONCAT(COUNT(*), '|', SUM(Debit), '|', SUM(Credit), '|', CHECKSUM_AGG(CHECKSUM(AccountCode, AccountName))) FROM JournalEntryLine", null),
        };
        return string.Join(";", parts);
    }

    private static async Task<T?> ScalarAsync<T>(SqlConnection sql, string text, Guid? id)
    {
        await using var cmd = new SqlCommand(text, sql);
        if (id.HasValue) cmd.Parameters.AddWithValue("@id", id.Value);
        var value = await cmd.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

    /// <summary>إدخال سطر خام قبل الهجرة: الأعمدة الإلزامية غير المعطاة تأخذ قيمة محايدة حسب نوعها.</summary>
    private static async Task InsertAsync(SqlConnection sql, string table, Dictionary<string, object?> values)
    {
        var required = new List<(string Name, string Type)>();
        await using (var cmd = new SqlCommand(@"SELECT c.name, t.name FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID(@t) AND c.is_nullable = 0 AND c.default_object_id = 0 AND c.is_identity = 0 AND c.is_computed = 0 AND t.name <> 'timestamp'", sql))
        {
            cmd.Parameters.AddWithValue("@t", table);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) required.Add((r.GetString(0), r.GetString(1)));
        }
        foreach (var (name, type) in required.Where(c => !values.ContainsKey(c.Name)))
            values[name] = type switch
            {
                "uniqueidentifier" => Guid.NewGuid(),
                "bit" => false,
                "int" or "bigint" or "smallint" or "tinyint" => 0,
                "decimal" or "numeric" or "float" or "real" or "money" => 0m,
                "datetime2" or "datetime" or "date" or "datetimeoffset" => new DateTime(2025, 1, 1),
                "varbinary" or "binary" => Array.Empty<byte>(),
                _ => "",
            };
        var cols = values.Keys.ToList();
        await using var insert = new SqlCommand(
            $"INSERT INTO [{table}] ({string.Join(",", cols.Select(c => $"[{c}]"))}) VALUES ({string.Join(",", cols.Select((_, i) => $"@p{i}"))})", sql);
        for (var i = 0; i < cols.Count; i++) insert.Parameters.AddWithValue($"@p{i}", values[cols[i]] ?? DBNull.Value);
        await insert.ExecuteNonQueryAsync();
    }
}
