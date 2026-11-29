using ERP.Service.Data;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// سطور القيود بحساباتها الحالية (docs/accountid-migration): الربط بمعرّف الحساب، والرمز والاسم المحفوظان في السطر لقطة تاريخية.
/// التقارير والفحوص تبحث وتجمّع بالرمز الحالي عبر <see cref="Current"/> فتبقى صحيحة بعد نقل الحساب أو إعادة ترقيمه.
/// </summary>
internal static class LedgerLines
{
    /// <summary>
    /// كل سطر قيد برمز حسابه واسمه الحاليين (غير متتبَّع). السطر القديم الذي لم يُحل معرّفه يبقى بلقطته كما كان قبل التحول.
    /// </summary>
    public static IQueryable<JournalEntryLine> Current(ErpDbContext db)
        => from l in db.Set<JournalEntryLine>().AsNoTracking()
           join a in db.Set<Account>().AsNoTracking() on l.AccountId equals (Guid?)a.Id into accounts
           from a in accounts.DefaultIfEmpty()
           select new JournalEntryLine
           {
               Id = l.Id, TenantId = l.TenantId, CreatedAt = l.CreatedAt, UpdatedAt = l.UpdatedAt,
               JournalEntryId = l.JournalEntryId, AccountId = l.AccountId,
               AccountCode = a != null ? a.Code : l.AccountCode,
               AccountName = a != null ? a.NameAr : l.AccountName,
               Debit = l.Debit, Credit = l.Credit, Notes = l.Notes, CostCenterId = l.CostCenterId, BankReconciliationId = l.BankReconciliationId,
           };

    /// <summary>سطور القيود على الحساب الذي رمزه الحالي <paramref name="code"/>.</summary>
    public static IQueryable<JournalEntryLine> OfCode(ErpDbContext db, string code) => Current(db).Where(l => l.AccountCode == code);

    /// <summary>سطور القيود على الحسابات التي رموزها الحالية ضمن <paramref name="codes"/>.</summary>
    public static IQueryable<JournalEntryLine> OfCodes(ErpDbContext db, ICollection<string> codes) => Current(db).Where(l => codes.Contains(l.AccountCode));
}
