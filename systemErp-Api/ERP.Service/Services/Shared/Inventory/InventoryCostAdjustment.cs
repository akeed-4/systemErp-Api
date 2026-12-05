using ERP.Service.Data;
using ERP.Service.Services.Accounting;

namespace ERP.Service.Services.Shared;

/// <summary>
/// تعديل تكلفة حركات شراء قائمة بعد ترحيلها (سند التكاليف الإضافية، تصحيح سعر فاتورة المشتريات) دون حركة كمية:
/// تتغير تكلفة الحركة نفسها ويُعاد بناء الصنف من حركاته وفق طريقة التكلفة الفعلية (<see cref="StockReplay"/>)، فيظهر
/// أثر التغيير على المخزون الباقي وحده؛ وحصة ما خرج من المخزون يقيّدها المستدعي على تكلفة المبيعات أو فرق السعر.
/// </summary>
internal static class InventoryCostAdjustment
{
    /// <summary>
    /// حركة الشراء لكل سطر فاتورة شراء. فاتورة عُدِّلت بعد ترحيلها لها حركات قديمة عُكست: تُؤخذ حركات آخر ترحيل وحدها.
    /// يُطابَق السطر بحركته بالصنف والكمية بترتيب الإنشاء. السطر بلا حركة يُرفض برسالة <paramref name="missingMessage"/> (باسم الصنف).
    /// </summary>
    public static async Task<Dictionary<Guid, StockMovement>> PurchaseMovementsAsync(ErpDbContext db, IEnumerable<Guid> invoiceItemIds,
        string missingMessage, CancellationToken ct)
    {
        var itemIds = invoiceItemIds.Distinct().ToList();
        var lines = await db.Set<PurchaseInvoiceItem>().AsNoTracking().Where(i => itemIds.Contains(i.Id)).OrderBy(i => i.CreatedAt).ToListAsync(ct);
        var invoiceIds = lines.Select(l => l.InvoiceId).Distinct().ToList();
        var moves = await db.Set<StockMovement>().Where(m => m.SourceId != null && invoiceIds.Contains(m.SourceId.Value)
            && (m.SourceType == "invoice" || m.SourceType == "invoice_reversal")).OrderBy(m => m.CreatedAt).ToListAsync(ct);
        var result = new Dictionary<Guid, StockMovement>();
        foreach (var invoiceLines in lines.GroupBy(l => l.InvoiceId))
        {
            var mine = moves.Where(m => m.SourceId == invoiceLines.Key).ToList();
            var lastReversal = mine.Where(m => m.SourceType == "invoice_reversal").Select(m => (DateTime?)m.CreatedAt).Max();
            var current = mine.Where(m => m.SourceType == "invoice" && m.Type == StockMovementType.InPurchase && (lastReversal == null || m.CreatedAt > lastReversal)).ToList();
            foreach (var line in invoiceLines)
            {
                var movement = current.FirstOrDefault(m => m.ItemId == line.ItemId && m.Quantity == InvoiceLineStock.BaseQuantity(line))
                    ?? current.FirstOrDefault(m => m.ItemId == line.ItemId)
                    ?? throw new ConflictException(string.Format(missingMessage, line.ItemName));
                current.Remove(movement);
                result[line.Id] = movement;
            }
        }
        return result;
    }

    /// <summary>
    /// يغيّر تكلفة الحركات (<paramref name="increases"/>: لكل حركة فرق تكلفة الوحدة الأساسية، سالب للتخفيض) ويعيد بناء تكلفة أصنافها.
    /// التغيّر يُحسب بإعادة البناء قبل التغيير وبعده (فلا يدخل فيه أي فرق سابق بين التكلفة الحية وحركاتها) ثم يُضاف للمتوسط الحي.
    /// يُرجع تغيّر قيمة كل صنف كما يراه حساب المخزون، ويسجّله في سجل الصنف بمرجع المستند.
    /// </summary>
    public static async Task<(Dictionary<Guid, decimal> ValueChange, CostingMethod Method)> ApplyAsync(ErpDbContext db, Dictionary<Guid, decimal> increases,
        string reference, string notes, Guid sourceId, CancellationToken ct)
    {
        var policy = await db.Set<CostingPolicy>().AsNoTracking().FirstOrDefaultAsync(ct) ?? new CostingPolicy();
        var ids = increases.Keys.ToList();
        var touched = await db.Set<StockMovement>().Where(m => ids.Contains(m.Id)).Select(m => m.ItemId).Distinct().ToListAsync(ct);
        var change = new Dictionary<Guid, decimal>();
        foreach (var itemId in touched)
        {
            var product = await db.Set<Product>().FirstAsync(p => p.Id == itemId, ct);
            var ordered = (await db.Set<StockMovement>().Where(m => m.ItemId == itemId).ToListAsync(ct)).OrderBy(m => m.Date).ThenBy(m => m.CreatedAt).ToList();
            var before = Replayed(product, ordered, policy);
            foreach (var m in ordered.Where(m => increases.ContainsKey(m.Id))) m.UnitCost = Math.Max(0, m.UnitCost + increases[m.Id]);
            var after = Replayed(product, ordered, policy);

            var liveBefore = InventoryValuation.Value(product);
            var delta = InventoryValuation.Value(after) - InventoryValuation.Value(before);
            if (product.CurrentStock > 0 && delta != 0)
                product.AverageCost = Math.Max(0, Math.Round(product.AverageCost + delta / product.CurrentStock, 4));
            if (after.LastPurchaseCost != before.LastPurchaseCost) product.LastPurchaseCost = after.LastPurchaseCost;
            change[itemId] = InventoryValuation.Value(product) - liveBefore;
            InventoryValuation.AddRevaluation(db, product, change[itemId], reference, notes, sourceId); // أثر المستند في سجل الصنف
        }
        await db.SaveChangesAsync(ct);
        return (change, policy.Method);
    }

    private static Product Replayed(Product product, List<StockMovement> ordered, CostingPolicy policy)
    {
        var copy = new Product { StandardCost = product.StandardCost, LastPurchaseCost = 0 };
        StockReplay.Apply(copy, ordered, policy);
        return copy;
    }
}
