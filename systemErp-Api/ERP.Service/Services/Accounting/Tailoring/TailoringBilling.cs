using ERP.Core.Contracts.Accounting;
using ERP.Core.Models.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using St = ERP.Core.Models.Accounting.TailoringOrderStatuses;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// فوترة أمر التفصيل: المفوتر = فاتورة العربون + فواتير التسليمات القائمة + الفواتير المرتبطة بالأمر مباشرة (مرجعها <c>tailoring_order</c>)
/// ناقص مرتجعاتها. فاتورة التسليم صافيها بعد استرداد العربون، فمجموع الثلاثة لا يتجاوز إجمالي الأمر ولا يُحسب العربون مرتين.
/// </summary>
public static class TailoringBilling
{
    public const string ReferenceType = "tailoring_order";

    /// <summary>الأوامر القابلة للفوترة: مؤكدة ولم تُلغَ.</summary>
    public static bool Billable(string status) => status != St.Draft && status != St.Cancelled;

    /// <summary>المفوتر لكل أمر؛ <paramref name="excludeInvoiceId"/> فاتورة تُعدَّل فلا تُحسب على نفسها.</summary>
    public static async Task<Dictionary<Guid, decimal>> InvoicedAsync(ErpDbContext db, IReadOnlyCollection<Guid> orderIds, Guid? excludeInvoiceId, CancellationToken ct)
    {
        var result = orderIds.Distinct().ToDictionary(id => id, _ => 0m);
        if (result.Count == 0) return result;
        var ids = result.Keys.ToList();

        var owner = (await OrderInvoicesAsync(db, ids, postedOnly: false, ct)).Where(x => x.Key != excludeInvoiceId).ToDictionary(x => x.Key, x => x.Value);
        if (owner.Count == 0) return result;
        var invoiceIds = owner.Keys.ToList();
        var totals = await db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id) && i.Status != "cancelled")
            .Select(i => new { i.Id, i.GrandTotal }).ToListAsync(ct);
        var returns = await db.Set<InvoiceBase>().AsNoTracking()
            .Where(i => i.IsReturn && i.OriginalInvoiceId != null && invoiceIds.Contains(i.OriginalInvoiceId.Value) && i.Status != "cancelled")
            .Select(i => new { OriginalId = i.OriginalInvoiceId!.Value, i.GrandTotal }).ToListAsync(ct);

        foreach (var t in totals) result[owner[t.Id]] += t.GrandTotal;
        foreach (var r in returns) result[owner[r.OriginalId]] -= Math.Abs(r.GrandTotal);
        foreach (var id in ids) result[id] = Math.Max(0, DocumentPricing.Round(result[id]));
        return result;
    }

    /// <summary>فواتير الأوامر (فاتورة ← أمرها): العربون، وفواتير التسليمات القائمة، والمرتبطة مباشرة (غير المرتجعات).</summary>
    public static async Task<Dictionary<Guid, Guid>> OrderInvoicesAsync(ErpDbContext db, IReadOnlyCollection<Guid> orderIds, bool postedOnly, CancellationToken ct)
    {
        var advance = await db.Set<TailoringOrder>().AsNoTracking().Where(o => orderIds.Contains(o.Id) && o.AdvanceInvoiceId != null)
            .Select(o => new { OrderId = o.Id, InvoiceId = o.AdvanceInvoiceId!.Value }).ToListAsync(ct);
        var deliveries = await db.Set<TailoringDelivery>().AsNoTracking()
            .Where(d => orderIds.Contains(d.OrderId) && d.Status == TailoringDeliveryStatuses.Posted && d.InvoiceId != null)
            .Select(d => new { d.OrderId, InvoiceId = d.InvoiceId!.Value }).ToListAsync(ct);
        var direct = await db.Set<InvoiceBase>().AsNoTracking()
            .Where(i => i.ReferenceType == ReferenceType && i.ReferenceId != null && orderIds.Contains(i.ReferenceId.Value) && !i.IsReturn
                && (postedOnly ? i.Status == "posted" : i.Status != "cancelled"))
            .Select(i => new { OrderId = i.ReferenceId!.Value, InvoiceId = i.Id }).ToListAsync(ct);
        return advance.Concat(deliveries).Concat(direct).GroupBy(x => x.InvoiceId).ToDictionary(g => g.Key, g => g.First().OrderId);
    }

    /// <summary>
    /// المستحق التحصيل لكل أمر: المتبقي على فواتيره المرحّلة الآجلة (مصدره <see cref="InvoiceBalances"/> الذي يتحقق منه توزيع السند)،
    /// بالفواتير المفتوحة ليوزَّع عليها سند القبض فلا يُحصَّل مبلغ مرتين.
    /// </summary>
    public static async Task<Dictionary<Guid, List<(Guid InvoiceId, string InvoiceNumber, decimal AmountDue)>>> OpenInvoicesAsync(
        ErpDbContext db, IReadOnlyCollection<Guid> orderIds, CancellationToken ct)
    {
        var result = orderIds.Distinct().ToDictionary(id => id, _ => new List<(Guid, string, decimal)>());
        var owner = await OrderInvoicesAsync(db, result.Keys.ToList(), postedOnly: true, ct);
        if (owner.Count == 0) return result;
        var invoiceIds = owner.Keys.ToList();
        var posted = await db.Set<InvoiceBase>().AsNoTracking().Where(i => invoiceIds.Contains(i.Id) && i.Status == "posted")
            .OrderBy(i => i.IssueDate).ThenBy(i => i.InvoiceNumber).Select(i => new { i.Id, i.InvoiceNumber }).ToListAsync(ct);
        var balances = await InvoiceBalances.ForAsync(db, posted.Select(i => i.Id).ToList(), null, ct);
        foreach (var i in posted)
            if (balances.TryGetValue(i.Id, out var b) && b.AmountDue > 0.005m)
                result[owner[i.Id]].Add((i.Id, i.InvoiceNumber, DocumentPricing.Round(b.AmountDue)));
        return result;
    }

    /// <summary>
    /// فاتورة مرتبطة بأمر: الأمر قائم ومؤكد، والعميل نفسه، وإجماليها لا يتجاوز المتبقي بلا فوترة (بلا العربون والدفعات السابقة).
    /// </summary>
    public static async Task EnsureCanBillAsync(ErpDbContext db, Guid orderId, Guid? partyId, decimal grandTotal, Guid? excludeInvoiceId, CancellationToken ct)
    {
        var o = await db.Set<TailoringOrder>().AsNoTracking().Where(x => x.Id == orderId)
            .Select(x => new { x.Status, x.CustomerId, x.GrandTotal, x.OrderNumber }).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(Messages.TailoringOrderNotFound);
        if (!Billable(o.Status)) throw new ConflictException(Messages.TailoringOrderNotConfirmed);
        if (partyId != o.CustomerId) throw new ValidationFailedException(Messages.TailoringOrderInvoiceCustomerMismatch);
        var invoiced = (await InvoicedAsync(db, new[] { orderId }, excludeInvoiceId, ct))[orderId];
        var remaining = Math.Max(0, DocumentPricing.Round(o.GrandTotal - invoiced));
        if (grandTotal - remaining > 0.01m)
            throw new ConflictException(string.Format(Messages.TailoringOrderInvoiceExceedsRemaining, o.OrderNumber, remaining.ToString("0.00")));
    }
}
