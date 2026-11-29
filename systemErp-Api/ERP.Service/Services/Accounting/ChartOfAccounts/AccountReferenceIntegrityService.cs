using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// فحص سلامة مراجع الحسابات (docs/accountid-migration، المرحلة 2) بالسجل المركزي الحي: لكل جدول ومرجع، يُملأ المعرّف الفارغ من حساب المنشأة
/// الذي رمزه مطابق، ثم تُسجَّل البقية (not_found) ومراجع الربط المتعارضة (mismatch). نتيجة غير نظيفة تمنع تغيير رموز الحسابات ونقلها.
/// </summary>
public class AccountReferenceIntegrityService : IAccountReferenceIntegrityService
{
    private const int ShownIssues = 500;
    private readonly ErpDbContext _db;
    public AccountReferenceIntegrityService(ErpDbContext db) => _db = db;

    public async Task<AccountReferenceIntegrityReport> GetAsync(CancellationToken ct = default)
    {
        var issues = _db.Set<AccountRefMigrationIssue>().AsNoTracking();
        var report = new AccountReferenceIntegrityReport
        {
            IssueCount = await issues.CountAsync(ct),
            ByColumn = await issues.GroupBy(i => new { i.TableName, i.CodeColumn, i.Reason })
                .Select(g => new AccountReferenceIssueGroupDto { TableName = g.Key.TableName, CodeColumn = g.Key.CodeColumn, Reason = g.Key.Reason, Count = g.Count() })
                .OrderBy(g => g.TableName).ThenBy(g => g.CodeColumn).ToListAsync(ct),
            Issues = await issues.OrderBy(i => i.TableName).ThenBy(i => i.CodeColumn).Take(ShownIssues)
                .Select(i => new AccountReferenceIssueDto { TableName = i.TableName, CodeColumn = i.CodeColumn, IdColumn = i.IdColumn, RowId = i.RowId, AccountCode = i.AccountCode, Reason = i.Reason })
                .ToListAsync(ct),
        };
        report.Passed = report.IssueCount == 0;
        return report;
    }

    public async Task<AccountReferenceIntegrityReport> RunAsync(CancellationToken ct = default)
    {
        var tenant = _db.CurrentTenantId;
        await using (var tx = _db.Database.CurrentTransaction == null ? await _db.Database.BeginTransactionAsync(ct) : null)
        {
            await ExecuteAsync(AccountReferenceSql.ClearIssues(forTenant: true), tenant, ct);
            foreach (var (table, code, id, snapshot) in Columns(_db.Model))
            {
                await ExecuteAsync(AccountReferenceSql.Backfill(table, code, id, forTenant: true), tenant, ct);
                await ExecuteAsync(AccountReferenceSql.CollectIssues(table, code, id, snapshot, forTenant: true), tenant, ct);
            }
            if (tx != null) await tx.CommitAsync(ct);
        }
        return await GetAsync(ct);
    }

    private Task ExecuteAsync(string sql, Guid tenant, CancellationToken ct)
        => _db.Database.ExecuteSqlRawAsync(sql, new object[] { new SqlParameter("@tenant", tenant) }, ct);

    /// <summary>(الجدول، عمود الرمز، عمود المعرّف، لقطة؟) لكل كيان مُخزَّن في النموذج يحمل مرجعاً مسجَّلاً (جداول TPC كلٌّ على حدة).</summary>
    public static IEnumerable<(string Table, string Code, string Id, bool Snapshot)> Columns(IModel model)
        => model.GetEntityTypes()
            .Where(t => !t.ClrType.IsAbstract && !t.IsOwned() && t.GetTableName() != null)
            .SelectMany(t => AccountReferences.All.Where(r => r.Entity.IsAssignableFrom(t.ClrType)).Select(r => (
                t.GetTableName()!,
                t.FindProperty(r.CodeProperty)!.GetColumnName(),
                t.FindProperty(r.IdProperty)!.GetColumnName(),
                r.Kind == AccountReferenceKind.Snapshot)))
            .Distinct();
}
