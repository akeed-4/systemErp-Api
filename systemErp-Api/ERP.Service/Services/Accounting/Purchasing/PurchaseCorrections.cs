using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

/// <summary>
/// ما تبنيه مستندات تصحيح فاتورة المشتريات المرحّلة على الفاتورة دون تعديلها: أسعارها وخصوماتها ومراكزها السارية، وكمياتها المرتجعة،
/// والحركات اللاحقة على أصنافها. مصدر واحد تستعمله خدمة التصحيح وبناء المرتجع وتعديل الفاتورة.
/// </summary>
internal static class PurchaseCorrections
{
    /// <summary>
    /// يطبّق على نسخة فاتورة غير متتبَّعة (AsNoTracking) ما رُحِّل عليها من تصحيحات بترتيب ترحيلها: سعر السطر وخصمه وخصم الفاتورة
    /// (تصحيح السعر) ومركز تكلفة السطر (نقل المراكز). فيُبنى المرتجع والتصحيح التالي على القيم السارية لا على ما صدر أولاً.
    /// </summary>
    public static async Task ApplyPostedAsync(ErpDbContext db, InvoiceBase invoice, CancellationToken ct)
    {
        if (invoice.Kind != InvoiceKind.Purchase || invoice.IsReturn) return;
        var corrections = await db.Set<PurchaseInvoiceCorrection>().AsNoTracking().Include(c => c.Lines)
            .Where(c => c.OriginalInvoiceId == invoice.Id && c.Status == PurchaseCorrectionStatus.Posted
                && (c.Type == PurchaseCorrectionType.PriceAdjustment || c.Type == PurchaseCorrectionType.CostCenterReclass))
            .ToListAsync(ct);
        if (corrections.Count == 0) return;
        var lineOf = invoice.Lines.ToDictionary(l => l.Id);
        foreach (var c in corrections.OrderBy(c => c.PostedAt).ThenBy(c => c.CreatedAt))
        {
            if (c.Type == PurchaseCorrectionType.PriceAdjustment) invoice.InvoiceDiscount = c.CorrectedInvoiceDiscount;
            foreach (var l in c.Lines)
            {
                if (l.OriginalLineId is not Guid id || !lineOf.TryGetValue(id, out var line)) continue;
                if (c.Type == PurchaseCorrectionType.PriceAdjustment) { line.UnitPrice = l.CorrectedUnitPrice; line.Discount = l.CorrectedDiscount; }
                else line.CostCenterId = l.ToCostCenterId;
            }
        }
    }

    /// <summary>
    /// الكمية المرتجعة من كل سطر (بوحدته) بمرتجعات المشتريات المرحّلة: المرتبطة بسطرها، وأسطر المرتجعات القديمة بلا سطر تُوزَّع على
    /// أسطر صنفها بترتيبها (كما يفعل سند التكاليف الإضافية).
    /// </summary>
    public static async Task<Dictionary<Guid, decimal>> ReturnedPerLineAsync(ErpDbContext db, InvoiceBase invoice, CancellationToken ct)
    {
        var items = await db.Set<PurchaseReturn>().AsNoTracking()
            .Where(r => r.OriginalInvoiceId == invoice.Id && r.Status == "posted")
            .SelectMany(r => r.Items).ToListAsync(ct);
        var lines = invoice.Lines.OrderBy(l => l.CreatedAt).ToList();
        var ids = lines.Select(l => l.Id).ToHashSet();
        var baseReturned = lines.ToDictionary(l => l.Id, _ => 0m);
        var unlinked = new Dictionary<Guid, decimal>();
        foreach (var i in items)
        {
            if (i.OriginalInvoiceItemId is Guid lineId && ids.Contains(lineId)) baseReturned[lineId] += InvoiceLineStock.BaseQuantity(i);
            else unlinked[i.ItemId] = unlinked.GetValueOrDefault(i.ItemId) + InvoiceLineStock.BaseQuantity(i);
        }
        foreach (var line in lines)
        {
            var left = unlinked.GetValueOrDefault(line.ItemId);
            if (left <= 0) continue;
            var take = Math.Min(left, Math.Max(0, InvoiceLineStock.BaseQuantity(line) - baseReturned[line.Id]));
            baseReturned[line.Id] += take;
            unlinked[line.ItemId] = left - take;
        }
        return lines.ToDictionary(l => l.Id, l => Math.Round(baseReturned[l.Id] / InvoiceLineStock.Factor(l), 4));
    }

    /// <summary>
    /// حركات كمية على أصناف الفاتورة بعد آخر ترحيل لها (غير حركاتها هي وإعادات التقييم): بعدها لا تُعكس الفاتورة كاملة،
    /// فعكسها يخرج الكمية بتكلفة اليوم ويقلب ترتيب ما بُني عليها.
    /// </summary>
    public static async Task<bool> HasLaterMovementsAsync(ErpDbContext db, InvoiceBase invoice, CancellationToken ct)
    {
        var ids = invoice.Lines.Where(InvoiceLineStock.MovesItself).Select(l => l.ItemId).Distinct().ToList();
        if (ids.Count == 0) return false;
        var postedAt = await db.Set<StockMovement>().AsNoTracking()
            .Where(m => m.SourceId == invoice.Id && m.SourceType == "invoice").MaxAsync(m => (DateTime?)m.CreatedAt, ct);
        if (postedAt == null) return false;
        return await db.Set<StockMovement>().AsNoTracking()
            .AnyAsync(m => ids.Contains(m.ItemId) && m.CreatedAt > postedAt && m.Type != StockMovementType.Revaluation
                && (m.SourceId == null || m.SourceId != invoice.Id), ct);
    }

    /// <summary>تصحيحات الفاتورة القائمة (غير الملغاة): أرقامها، لرسائل المنع.</summary>
    public static Task<List<string>> ActiveNumbersAsync(ErpDbContext db, Guid invoiceId, CancellationToken ct)
        => db.Set<PurchaseInvoiceCorrection>().AsNoTracking()
            .Where(c => c.OriginalInvoiceId == invoiceId && c.Status != PurchaseCorrectionStatus.Cancelled)
            .OrderBy(c => c.CreatedAt).Select(c => c.CorrectionNumber).ToListAsync(ct);

    /// <summary>فرق المستحق على الفاتورة من تصحيحاتها المرحّلة على حساب المورد (لا على حساب تسوية)، بعملتها.</summary>
    public static async Task<Dictionary<Guid, decimal>> DueAdjustmentsAsync(ErpDbContext db, IReadOnlyCollection<Guid> invoiceIds, DateTime? before, CancellationToken ct)
        => (await db.Set<PurchaseInvoiceCorrection>().AsNoTracking()
                .Where(c => invoiceIds.Contains(c.OriginalInvoiceId) && c.Status == PurchaseCorrectionStatus.Posted
                    && c.SettlementAccountCode == null && c.SettlementAccountId == null
                    && c.Type == PurchaseCorrectionType.PriceAdjustment && (before == null || c.Date < before))
                .GroupBy(c => c.OriginalInvoiceId).Select(g => new { g.Key, Sum = g.Sum(c => c.TotalDifference) }).ToListAsync(ct))
            .ToDictionary(x => x.Key, x => x.Sum);

    /// <summary>سطر يمنع التعديل الكامل (عكس الفاتورة وإعادة ترحيلها): ما استُهلك من حركة شرائه وما يتاح الآن في موقعه، بالوحدة الأساسية.</summary>
    public sealed record FullEditBlocker(InvoiceItemBase Line, decimal Consumed, decimal Available);

    /// <summary>
    /// يمنع التعديل الكامل لفاتورة مشتريات مرحّلة إذا تلت ترحيلها حركات على أصنافها، أو لم يعد رصيد موقع سطر يكفي لإخراج كميته:
    /// يُرجع السطر الأشد أثراً (الأكثر استهلاكاً، ثم الناقص رصيده) لرسالة تبيّن المستهلك والمتاح؛ وإلا null.
    /// </summary>
    public static async Task<FullEditBlocker?> FullEditBlockerAsync(ErpDbContext db, InvoiceBase invoice, CancellationToken ct)
    {
        var lines = invoice.Lines.Where(InvoiceLineStock.MovesItself).OrderBy(l => l.CreatedAt).ToList();
        if (lines.Count == 0) return null;
        var later = await HasLaterMovementsAsync(db, invoice, ct);
        var consumed = new Dictionary<Guid, decimal>();
        try
        {
            foreach (var (lineId, m) in await InventoryCostAdjustment.PurchaseMovementsAsync(db, lines.Select(l => l.Id), Messages.PurchaseCorrectionMovementMissing, ct))
                consumed[lineId] = m.Quantity - m.RemainingQuantity;
        }
        catch (ConflictException) { /* فاتورة قديمة بلا حركة مطابقة: يُحكم بالرصيد المتاح وحده */ }

        FullEditBlocker? worst = null;
        var worstShort = false;
        foreach (var line in lines)
        {
            var site = TradeInvoiceEngine.SiteOf(invoice, line);
            var available = site is Guid s ? await WarehouseStocks.QuantityAsync(db, line.ItemId, s, ct) : 0;
            var used = consumed.GetValueOrDefault(line.Id);
            var isShort = available < InvoiceLineStock.BaseQuantity(line);
            if (!later && !isShort && used <= 0) continue;
            if (worst == null || used > worst.Consumed || used == worst.Consumed && isShort && !worstShort)
                (worst, worstShort) = (new FullEditBlocker(line, used, available), isShort);
        }
        return worst;
    }

    /// <summary>
    /// نوع ما تغيّر في فاتورة مشتريات مرحّلة بين المحفوظ (<paramref name="stored"/>) والمبني من طلب التعديل (<paramref name="fresh"/>):
    /// مفتاح رسالة وصفه، أو null إذا لم يتغير إلا ما لا يمس القيد والحركات (البيان، رقم فاتورة المورد).
    /// تُقارَن الأسطر مجموعةً لا ترتيباً.
    /// </summary>
    public static string? FinancialChangeKind(InvoiceBase stored, InvoiceBase fresh)
    {
        static string Lines(InvoiceBase i, Func<InvoiceItemBase, string> key)
            => string.Join("|", i.Lines.Select(key).OrderBy(k => k, StringComparer.Ordinal));
        static string Qty(InvoiceItemBase l) => $"{l.ItemId}:{l.Unit}:{l.UnitFactor:0.######}:{l.Quantity:0.####}:{l.BatchNumber}:{l.ItemBatchId}:{l.ProjectResourceId}";
        static string Prices(InvoiceItemBase l) => $"{Qty(l)}:{l.UnitPrice:0.####}:{l.Discount:0.####}:{l.VatRate:0.####}:{l.VatAmount:0.##}:{l.VatAmountOverride:0.##}:{l.VatCategory}:{l.ExciseTaxAmount:0.##}";
        static string Centers(InvoiceItemBase l) => $"{Qty(l)}:{l.WarehouseId}:{l.CostCenterId}";

        if (Lines(stored, Qty) != Lines(fresh, Qty)) return Messages.PostedPurchaseEditKindQuantities;
        if (Lines(stored, Prices) != Lines(fresh, Prices) || stored.InvoiceDiscount != fresh.InvoiceDiscount || stored.GrandTotal != fresh.GrandTotal
            || stored.VatTotal != fresh.VatTotal || stored.PricingMethod != fresh.PricingMethod || stored.VatTreatment != fresh.VatTreatment)
            return Messages.PostedPurchaseEditKindPrices;
        if (Lines(stored, Centers) != Lines(fresh, Centers) || stored.WarehouseId != fresh.WarehouseId || stored.CostCenterId != fresh.CostCenterId
            || stored.JournalCostCentersJson != fresh.JournalCostCentersJson)
            return Messages.PostedPurchaseEditKindCostCenters;
        static string Splits(InvoiceBase i) => string.Join("|", i.PaymentSplits.Select(s => $"{s.Method}:{s.PaymentMethodCode}:{s.Amount:0.##}").OrderBy(k => k, StringComparer.Ordinal));
        var otherChanged = stored.SupplierId != fresh.SupplierId || stored.PartyId != fresh.PartyId || stored.PartyName != fresh.PartyName
            || stored.PartyVatNumber != fresh.PartyVatNumber || stored.IssueDate.Date != fresh.IssueDate.Date || stored.InvoiceType != fresh.InvoiceType
            || stored.PaymentMethod != fresh.PaymentMethod || stored.PaymentMethodCode != fresh.PaymentMethodCode || Splits(stored) != Splits(fresh)
            || stored.CurrencyCode != fresh.CurrencyCode || stored.ExchangeRate != fresh.ExchangeRate
            || stored.InventoryAccountCode != fresh.InventoryAccountCode || stored.InventoryAccountId != fresh.InventoryAccountId
            || stored.CogsAccountCode != fresh.CogsAccountCode || stored.CogsAccountId != fresh.CogsAccountId
            || stored.SettlementAccountCode != fresh.SettlementAccountCode || stored.SettlementAccountId != fresh.SettlementAccountId
            || (stored as PurchaseInvoice)?.DeliveryDeferred != (fresh as PurchaseInvoice)?.DeliveryDeferred;
        return otherChanged ? Messages.PostedPurchaseEditKindOther : null;
    }
}
