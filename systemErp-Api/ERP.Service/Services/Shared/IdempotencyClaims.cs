using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

/// <summary>
/// حماية إنشاء المستندات من التكرار عند إعادة إرسال الطلب نفسه (انقطاع الاتصال بعد الحفظ، أو نقرتان). يُستدعى أول معاملة الإنشاء:
/// <list type="bullet">
/// <item>معرّف أُنشئ به مستند من قبل: يُرجع معرّف ذلك المستند فيعيده المتصل كما هو.</item>
/// <item>معرّف جديد: يُحجز بصف في <see cref="IdempotencyRecord"/> يُحفظ فوراً داخل المعاملة؛ الطلب المتزامن بالمعرّف نفسه
/// ينتظر قفل الفهرس الفريد ثم يُرفض بتعارض، والمعاملة الفاشلة تتراجع بحجزها فتصح إعادة المحاولة.</item>
/// </list>
/// بلا معرّف (مستندات النظام والواجهات القديمة) لا أثر له.
/// </summary>
internal static class IdempotencyClaims
{
    public const string Voucher = "voucher";
    public const string JournalEntry = "journal_entry";

    public sealed class Claim
    {
        private readonly IdempotencyRecord? _record;
        internal Claim(IdempotencyRecord? record, Guid? existing) { _record = record; ExistingDocumentId = existing; }

        /// <summary>المستند الذي أنشأه الطلب نفسه من قبل، أو null.</summary>
        public Guid? ExistingDocumentId { get; }

        /// <summary>يربط الحجز بالمستند المنشأ (يُحفظ مع حفظ المستند في المعاملة نفسها).</summary>
        public void Complete(Guid documentId)
        {
            if (_record != null) _record.DocumentId = documentId;
        }

        /// <summary>
        /// الربط بعد عمليات قد تفرّغ متتبّع التغييرات (إعادة محاولة الترحيل): تحديث مباشر للصف داخل المعاملة نفسها.
        /// </summary>
        public async Task CompleteAsync(ErpDbContext db, Guid documentId, CancellationToken ct)
        {
            if (_record == null) return;
            _record.DocumentId = documentId;
            var id = _record.Id;
            await db.Set<IdempotencyRecord>().Where(r => r.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.DocumentId, documentId), ct);
        }
    }

    public static async Task<Claim> ClaimAsync(ErpDbContext db, string scope, Guid? key, CancellationToken ct)
    {
        if (key is not { } k || k == Guid.Empty) return new Claim(null, null);
        var existing = await db.Set<IdempotencyRecord>().AsNoTracking()
            .Where(r => r.Scope == scope && r.Key == k).Select(r => new { r.DocumentId }).FirstOrDefaultAsync(ct);
        if (existing != null)
            return existing.DocumentId is { } id ? new Claim(null, id) : throw new ConflictException(Messages.DuplicateRequestInProgress);

        var record = new IdempotencyRecord { Scope = scope, Key = k };
        db.Add(record);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            db.Entry(record).State = EntityState.Detached;
            throw new ConflictException(Messages.DuplicateRequestInProgress);
        }
        return new Claim(record, null);
    }
}
