using ERP.Service.Services.Shared;
using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;

using DevExtreme.AspNet.Data.ResponseModel;

namespace ERP.Service.Services.Accounting;

/// <summary>تقارير المخزون: كل تقرير استعلام يُنفَّذ في قاعدة البيانات (مع خيارات DevExtreme)، ولا تُحمَّل الحركات إلى الذاكرة.</summary>
public class InventoryReportService : IInventoryReportService
{
    private readonly ErpDbContext _db;
    public InventoryReportService(ErpDbContext db) => _db = db;

    private static void ValidatePeriod(ReportQueryDto q, bool includeStart = true)
    {
        if (includeStart && q.DateFrom.HasValue && q.DateTo.HasValue && q.DateFrom.Value.Date > q.DateTo.Value.Date)
            throw new ValidationFailedException("تاريخ البداية يجب أن يكون في أو قبل تاريخ النهاية.");
    }

    private sealed class SignedMovement
    {
        public Guid Id { get; set; }
        public Guid ItemId { get; set; }
        public Guid? WarehouseId { get; set; }
        public DateTime Date { get; set; }
        public DateTime CreatedAt { get; set; }
        public StockMovementType Type { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        /// <summary>ما غيّرته الحركة في قيمة الصنف الدفترية (StockMovement.ValueChange).</summary>
        public decimal ValueChange { get; set; }
        public decimal? UnitPrice { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        /// <summary>+1 وارد، −1 صادر، 0 بلا أثر.</summary>
        public int Sign { get; set; }
    }

    private IQueryable<StockMovement> Movements(ReportQueryDto q)
    {
        var m = _db.Set<StockMovement>().AsNoTracking().AsQueryable();
        return q.WarehouseId.HasValue ? m.Where(x => x.WarehouseId == q.WarehouseId) : m;
    }

    // على مستوى المنشأة التحويل بين المواقع أثره صفر؛ وعلى مستوى موقع بعينه هو وارد أو صادر
    private IQueryable<SignedMovement> SignedMovements(ReportQueryDto q)
    {
        var transfer = q.WarehouseId.HasValue ? 1 : 0;
        return Movements(q).Select(m => new SignedMovement
        {
            Id = m.Id, ItemId = m.ItemId, WarehouseId = m.WarehouseId, Date = m.Date, CreatedAt = m.CreatedAt, Type = m.Type, Quantity = m.Quantity,
            UnitCost = m.UnitCost, ValueChange = m.ValueChange, UnitPrice = m.UnitPrice, ReferenceNumber = m.ReferenceNumber,
            Sign = m.Type == StockMovementType.InPurchase || m.Type == StockMovementType.AdjustmentIn ? 1
                : m.Type == StockMovementType.TransferIn ? transfer
                : m.Type == StockMovementType.TransferOut ? -transfer
                : m.Type == StockMovementType.Revaluation ? 0
                : -1,
        });
    }

    private IQueryable<Product> ProductsQuery(ReportQueryDto q)
    {
        var p = _db.Set<Product>().AsNoTracking().AsQueryable();
        if (q.ItemId.HasValue) p = p.Where(x => x.Id == q.ItemId);
        if (!string.IsNullOrWhiteSpace(q.Category)) p = p.Where(x => x.Category == q.Category);
        return p;
    }

    private IQueryable<InventoryAuditRowDto> InventoryAuditQuery(ReportQueryDto q)
    {
        // لموقع بعينه: الكمية رصيده فيه، بالتكلفة الموحّدة للصنف.
        var stocks = _db.Set<WarehouseStock>().AsNoTracking().Where(s => s.WarehouseId == q.WarehouseId);
        var rows = q.WarehouseId.HasValue
            ? ProductsQuery(q).Select(p => new { p, Quantity = stocks.Where(s => s.ItemId == p.Id).Sum(s => s.Quantity), UnitCost = p.AverageCost })
            : ProductsQuery(q).Select(p => new { p, Quantity = p.CurrentStock, UnitCost = p.AverageCost });

        // الجرد لقطة رصيد حتى نهاية اليوم المحدد. نرجع صافي حركات ما بعده من الرصيد الحالي؛
        // تكلفة الوحدة التاريخية تُستعاد من تغيّر قيمة المخزون على مستوى المنشأة.
        if (q.EndExclusive() is { } end)
        {
            var laterForWarehouse = SignedMovements(q).Where(m => m.Date >= end)
                .GroupBy(m => m.ItemId)
                .Select(g => new { ItemId = g.Key, Quantity = g.Sum(m => m.Sign * m.Quantity) });
            var laterForCompany = SignedMovements(new ReportQueryDto()).Where(m => m.Date >= end)
                .GroupBy(m => m.ItemId)
                .Select(g => new
                {
                    ItemId = g.Key,
                    Quantity = g.Sum(m => m.Sign * m.Quantity),
                    Value = g.Sum(m => m.ValueChange),
                });

            rows = from r in rows
                   join w in laterForWarehouse on r.p.Id equals w.ItemId into warehouseChanges
                   from w in warehouseChanges.DefaultIfEmpty()
                   join c in laterForCompany on r.p.Id equals c.ItemId into companyChanges
                   from c in companyChanges.DefaultIfEmpty()
                   let historicalCompanyQuantity = r.p.CurrentStock - ((decimal?)c.Quantity ?? 0m)
                   let historicalCompanyValue = r.p.CurrentStock * r.p.AverageCost - ((decimal?)c.Value ?? 0m)
                   select new
                   {
                       p = r.p,
                       Quantity = r.Quantity - ((decimal?)w.Quantity ?? 0m),
                       UnitCost = historicalCompanyQuantity == 0 ? r.p.AverageCost : historicalCompanyValue / historicalCompanyQuantity,
                   };
        }

        return rows.Select(r => new InventoryAuditRowDto
        {
            ItemId = r.p.Id, Sku = r.p.Sku, Barcode = r.p.Barcode, ItemName = r.p.NameAr, Category = r.p.Category, Unit = r.p.Unit,
            SystemQuantity = r.Quantity, AverageUnitCost = r.UnitCost,
            SystemValuation = Math.Round(r.Quantity * r.UnitCost, 2),
        });
    }

    private IQueryable<ItemMovementSummaryRowDto> ItemMovementsQuery(ReportQueryDto q)
    {
        DateTime? start = q.DateFrom, end = q.EndExclusive();
        var hasStart = start.HasValue;
        var movements = SignedMovements(q);
        if (end.HasValue) movements = movements.Where(m => m.Date < end);

        // مجاميع الحركات لكل صنف في مرور واحد: ما قبل الفترة رصيد افتتاحي، وما فيها حركتها
        var totals = from m in movements
                     group m by m.ItemId into g
                     select new
                     {
                         ItemId = g.Key,
                         Opening = g.Sum(m => hasStart && m.Date < start ? m.Sign * m.Quantity : 0m),
                         Net = g.Sum(m => !hasStart || m.Date >= start ? m.Sign * m.Quantity : 0m),
                         PurchaseIn = g.Sum(m => (!hasStart || m.Date >= start) && m.Type == StockMovementType.InPurchase ? m.Quantity : 0m),
                         SalesOut = g.Sum(m => (!hasStart || m.Date >= start) && m.Type == StockMovementType.OutSales ? m.Quantity : 0m),
                         Returns = g.Sum(m => (!hasStart || m.Date >= start) && (m.ReferenceNumber.StartsWith("SRET-") || m.ReferenceNumber.StartsWith("PRET-")) ? m.Quantity : 0m),
                     };
        return from p in ProductsQuery(q)
               join t in totals on p.Id equals t.ItemId into matched
               from t in matched.DefaultIfEmpty()
               select new { p, Opening = (decimal?)t.Opening ?? 0m, Net = (decimal?)t.Net ?? 0m, t } into r
               select new ItemMovementSummaryRowDto
               {
                   ItemId = r.p.Id, Sku = r.p.Sku, ItemName = r.p.NameAr, Category = r.p.Category, Unit = r.p.Unit,
                   OpeningStock = r.Opening,
                   PurchaseInQty = (decimal?)r.t.PurchaseIn ?? 0m, SalesOutQty = (decimal?)r.t.SalesOut ?? 0m, ReturnsQty = (decimal?)r.t.Returns ?? 0m,
                   ClosingStock = r.Opening + r.Net,
                   AverageCost = r.p.AverageCost, TotalStockValue = Math.Round((r.Opening + r.Net) * r.p.AverageCost, 2),
               };
    }

    /// <summary>
    /// بطاقة الصنف: حركات الفترة، والرصيد الجاري (كمية وقيمة) لكل حركة يُحسب في قاعدة البيانات: مجموع كل ما سبقها
    /// (ومنه ما قبل الفترة) بترتيب التاريخ ثم وقت التسجيل.
    /// </summary>
    private IQueryable<DetailedItemLedgerEntryDto> ItemLedgerQuery(ReportQueryDto q)
    {
        if (!q.ItemId.HasValue) throw new ValidationFailedException(Messages.SelectItemForItemCard);
        // إعادة التقييم بلا كمية لكنها تغيّر القيمة: تظهر في البطاقة
        var all = SignedMovements(q).Where(m => m.ItemId == q.ItemId && (m.Sign != 0 || m.Type == StockMovementType.Revaluation));
        // قيمة الصنف دفترية على مستوى المنشأة: مجموع ما غيّرته كل حركة (ومنه إعادة تسعير الرصيد). ولموقع بعينه لا قيمة دفترية مستقلة:
        // الكمية × تكلفة الحركة كما كانت
        var byWarehouse = q.WarehouseId.HasValue;
        var period = all;
        if (q.DateFrom.HasValue) period = period.Where(m => m.Date >= q.DateFrom);
        if (q.DateTo.HasValue) period = period.Where(m => m.Date < q.EndExclusive());

        period = q.MovementType switch
        {
            "sales_return" => period.Where(m => m.ReferenceNumber.StartsWith("SRET-")),
            "purchase_return" => period.Where(m => m.ReferenceNumber.StartsWith("PRET-")),
            "purchase" => period.Where(m => m.Type == StockMovementType.InPurchase && !m.ReferenceNumber.StartsWith("SRET-") && !m.ReferenceNumber.StartsWith("PRET-")),
            "sales" => period.Where(m => m.Type == StockMovementType.OutSales && !m.ReferenceNumber.StartsWith("SRET-") && !m.ReferenceNumber.StartsWith("PRET-")),
            "adjustment" => period.Where(m => m.Type == StockMovementType.AdjustmentIn || m.Type == StockMovementType.AdjustmentOut),
            "transfer" => period.Where(m => m.Type == StockMovementType.TransferIn || m.Type == StockMovementType.TransferOut),
            "revaluation" => period.Where(m => m.Type == StockMovementType.Revaluation),
            _ => period,
        };
        var warehouses = _db.Set<Warehouse>().AsNoTracking();

        return period.Select(m => new DetailedItemLedgerEntryDto
        {
            Id = m.Id, ItemId = m.ItemId, Date = m.Date, CreatedAt = m.CreatedAt, DocNumber = m.ReferenceNumber,
            // المرتجعات تُعرف ببادئة رقم مستندها (كما في ملخص حركة الأصناف)
            DocType = m.ReferenceNumber.StartsWith("SRET-") ? "sales_return"
                : m.ReferenceNumber.StartsWith("PRET-") ? "purchase_return"
                : m.Type == StockMovementType.InPurchase ? "purchase"
                : m.Type == StockMovementType.OutSales ? "sales"
                : m.Type == StockMovementType.AdjustmentIn ? "adjustment_in"
                : m.Type == StockMovementType.AdjustmentOut ? "adjustment_out"
                : m.Type == StockMovementType.TransferIn ? "transfer_in"
                : m.Type == StockMovementType.TransferOut ? "transfer_out" : "revaluation",
            WarehouseId = m.WarehouseId,
            WarehouseName = warehouses.Where(w => w.Id == m.WarehouseId).Select(w => w.NameAr).FirstOrDefault(),
            QuantityIn = m.Sign > 0 ? m.Quantity : 0m, QuantityOut = m.Sign < 0 ? m.Quantity : 0m,
            UnitCost = m.UnitCost, UnitPrice = m.UnitPrice,
            TotalValue = byWarehouse ? Math.Round(m.Quantity * m.UnitCost, 2) : Math.Abs(m.ValueChange),
            RunningStockBalance = all
                .Where(p => p.Date < m.Date || (p.Date == m.Date && (p.CreatedAt < m.CreatedAt || (p.CreatedAt == m.CreatedAt && p.Id.CompareTo(m.Id) <= 0))))
                .Sum(p => p.Sign * p.Quantity),
            RunningStockValue = Math.Round(all
                .Where(p => p.Date < m.Date || (p.Date == m.Date && (p.CreatedAt < m.CreatedAt || (p.CreatedAt == m.CreatedAt && p.Id.CompareTo(m.Id) <= 0))))
                .Sum(p => byWarehouse ? p.Sign * p.Quantity * p.UnitCost : p.ValueChange), 2),
        });
    }

    private IQueryable<CommercialTradeRowDto> CommercialTradeQuery(ReportQueryDto q)
    {
        var inv = _db.Set<InvoiceBase>().AsNoTracking().Where(i => i.Status == "posted");
        var items = _db.Set<InvoiceItemBase>().AsNoTracking(); // بنود كل جداول الفواتير (البند يشير إلى رأس جدوله)
        if (q.DateFrom.HasValue) inv = inv.Where(i => i.IssueDate >= q.DateFrom);
        if (q.DateTo.HasValue) inv = inv.Where(i => i.IssueDate < q.EndExclusive());
        if (q.WarehouseId.HasValue) inv = inv.Where(i => i.WarehouseId == q.WarehouseId.Value);
        if (!string.IsNullOrWhiteSpace(q.DocType) && Enum.TryParse<InvoiceKind>(q.DocType.Replace("_", ""), true, out var kind))
            inv = inv.Where(i => i.Kind == kind);
        var moduleScope = ReportModuleScope.Normalize(q.Module);
        if (moduleScope != null) inv = inv.Where(i => moduleScope.Contains(i.Module));
        var users = _db.Set<User>().AsNoTracking();
        // كل فاتورة مرحّلة تدخل كما في القيد، مرتبطة بالهيئة أم لا: الإيراد صافيها قبل الضريبة والضريبة عمود مستقل.
        // المرتجع بالسالب في كل المبالغ (مجمل الربح مخزّن بإشارته أصلاً) فتصح إجماليات الأعمدة.
        // نسبة الربح على التكلفة؛ ومندوب المبيعات المسند إليه المستند وإلا منشئه.
        return from i in inv
               let s = i.IsReturn || i.Kind == InvoiceKind.SalesReturn || i.Kind == InvoiceKind.PurchaseReturn ? -1m : 1m
               select new CommercialTradeRowDto
               {
                   Id = i.Id, DocNumber = i.InvoiceNumber, Date = i.IssueDate, Type = i.Kind, PartyName = i.PartyName, VatNumber = i.PartyVatNumber,
                   ItemsCount = items.Count(it => it.InvoiceId == i.Id),
                   GrossTotal = s * (i.Subtotal + i.DiscountTotal),
                   InvoiceDiscount = s * i.InvoiceDiscount,
                   ItemsDiscountTotal = s * i.ItemsDiscountTotal,
                   DiscountTotal = s * i.DiscountTotal,
                   Subtotal = s * i.Subtotal,
                   ExciseTaxTotal = s * i.ExciseTaxTotal,
                   AmountAfterOtherTaxes = s * (i.Subtotal + i.ExciseTaxTotal),
                   VatTotal = s * i.VatTotal,
                   GrandTotal = s * i.GrandTotal,
                   CurrencyCode = i.CurrencyCode, ExchangeRate = i.ExchangeRate,
                   CogsTotal = s * i.TotalCost, GrossProfit = i.GrossProfit,
                   GrossProfitMarginPercent = i.Subtotal == 0 ? 0m : Math.Round(i.GrossProfit / i.Subtotal * 100, 2),
                   ProfitPercent = i.TotalCost == 0 ? 0m : Math.Round(i.GrossProfit / i.TotalCost * 100, 2),
                   SalesRepName = users.Where(u => u.Id == (i.AssignedToUserId ?? i.CreatedByUserId)).Select(u => u.Name).FirstOrDefault(),
                   ZatcaStatus = i.ZatcaStatus,
               };
    }

    /// <summary>
    /// الحركة التجارية لكل صنف: بنود الفواتير المرحّلة (مبيعات ومرتجعها، أو مشتريات ومرتجعها) مجمّعة بالصنف. القيمة قبل الضريبة بعد خصم
    /// البند؛ المرتجع منفصل ويُطرح في الصافي؛ وفي المبيعات تكلفة المباع (الكمية × تكلفة الوحدة المثبّتة على البند) ومجمل الربح.
    /// البنود بلا صنف (خدمة حرة أو بند عقد) لا تدخل تقرير الأصناف.
    /// </summary>
    private IQueryable<ItemTradeRowDto> ItemTradeQuery(ReportQueryDto q)
    {
        var purchases = string.Equals(q.DocType, "purchase", StringComparison.OrdinalIgnoreCase);
        var (main, ret) = purchases ? (InvoiceKind.Purchase, InvoiceKind.PurchaseReturn) : (InvoiceKind.Sales, InvoiceKind.SalesReturn);
        var inv = _db.Set<InvoiceBase>().AsNoTracking().Where(i => i.Status == "posted" && (i.Kind == main || i.Kind == ret));
        if (q.DateFrom.HasValue) inv = inv.Where(i => i.IssueDate >= q.DateFrom);
        if (q.DateTo.HasValue) inv = inv.Where(i => i.IssueDate < q.EndExclusive());
        // الموقع على مستوى السطر (موقعه الفعلي؛ السطر القديم بلا موقع = موقع مستنده)، فسطر من موقع آخر يُحسب لموقعه
        var siteId = q.WarehouseId;
        var moduleScope = ReportModuleScope.Normalize(q.Module);
        if (moduleScope != null) inv = inv.Where(i => moduleScope.Contains(i.Module));
        if (q.ItemId.HasValue) inv = inv.Where(i => _db.Set<InvoiceItemBase>().Any(it => it.InvoiceId == i.Id && it.ItemId == q.ItemId));

        var lines = from it in _db.Set<InvoiceItemBase>().AsNoTracking()
                    join i in inv on it.InvoiceId equals i.Id
                    where it.ItemId != Guid.Empty && (!q.ItemId.HasValue || it.ItemId == q.ItemId)
                        && (!siteId.HasValue || (it.WarehouseId ?? i.WarehouseId) == siteId)
                    let isRet = i.IsReturn || i.Kind == ret
                    select new
                    {
                        // الكمية بالوحدة الأساسية (السطر بوحدة بديلة × معاملها) فتُجمع أسطر الصنف بوحداتها المختلفة
                        it.ItemId, it.Sku, it.ItemName, Unit = it.UnitFactor == 1 ? it.Unit : _db.Set<Product>().Where(p => p.Id == it.ItemId).Select(p => p.Unit).FirstOrDefault() ?? it.Unit,
                        i.Id, i.PartyName, i.IssueDate, isRet,
                        Quantity = it.Quantity * it.UnitFactor, it.TotalBeforeVat, it.VatAmount, LineCost = it.Quantity * it.UnitCost,
                    };
        // التجميع أولاً بمجاميع شرطية بسيطة (لا let ولا Where داخل المجموعة: EF لا يترجم Select على المجموعة بلا تجميع)،
        // ثم الحقول المشتقة في إسقاط ثانٍ على نتيجة التجميع؛ يبقى استعلاماً واحداً فالترقيم والفلترة والإجماليات من السرفر.
        var totals = from l in lines
                     group l by l.ItemId into g
                     select new
                     {
                         ItemId = g.Key, Sku = g.Max(x => x.Sku), ItemName = g.Max(x => x.ItemName), Unit = g.Max(x => x.Unit),
                         DocumentsCount = g.Select(x => x.Id).Distinct().Count(), PartiesCount = g.Select(x => x.PartyName).Distinct().Count(),
                         Qty = g.Sum(x => x.isRet ? 0m : x.Quantity),
                         Value = g.Sum(x => x.isRet ? 0m : x.TotalBeforeVat),
                         RQty = g.Sum(x => x.isRet ? x.Quantity : 0m),
                         RValue = g.Sum(x => x.isRet ? x.TotalBeforeVat : 0m),
                         Cost = g.Sum(x => x.isRet ? -x.LineCost : x.LineCost),
                         VatTotal = g.Sum(x => x.isRet ? -x.VatAmount : x.VatAmount),
                         LastDate = g.Max(x => (DateTime?)x.IssueDate),
                     };
        return from t in totals
               let cost = purchases ? 0m : t.Cost
               select new ItemTradeRowDto
               {
                   ItemId = t.ItemId, Sku = t.Sku, ItemName = t.ItemName, Unit = t.Unit,
                   DocumentsCount = t.DocumentsCount, PartiesCount = t.PartiesCount,
                   Quantity = t.Qty, Value = t.Value, ReturnQuantity = t.RQty, ReturnValue = t.RValue,
                   NetQuantity = t.Qty - t.RQty, NetValue = t.Value - t.RValue,
                   AveragePrice = t.Qty - t.RQty == 0 ? 0m : Math.Round((t.Value - t.RValue) / (t.Qty - t.RQty), 4),
                   VatTotal = t.VatTotal,
                   Cost = cost, Profit = purchases ? 0m : t.Value - t.RValue - cost,
                   ProfitPercent = purchases || t.Value - t.RValue == 0 ? 0m : Math.Round((t.Value - t.RValue - cost) / (t.Value - t.RValue) * 100, 2),
                   LastDate = t.LastDate,
               };
    }

    public Task<LoadResult> LoadItemTradeAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q);
        return ReportLoader.LoadAsync(ItemTradeQuery(q), options, nameof(ItemTradeRowDto.ItemId), ct, EntityLoader.Desc(nameof(ItemTradeRowDto.NetValue)));
    }

    public Task<LoadResult> LoadInventoryAuditAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q, includeStart: false);
        return ReportLoader.LoadAsync(InventoryAuditQuery(q), options, nameof(InventoryAuditRowDto.ItemId), ct, EntityLoader.Asc(nameof(InventoryAuditRowDto.Sku)));
    }

    public Task<LoadResult> LoadItemMovementsAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q);
        return ReportLoader.LoadAsync(ItemMovementsQuery(q), options, nameof(ItemMovementSummaryRowDto.ItemId), ct, EntityLoader.Asc(nameof(ItemMovementSummaryRowDto.Sku)));
    }

    public Task<LoadResult> LoadItemLedgerAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q);
        return ReportLoader.LoadAsync(ItemLedgerQuery(q), options, nameof(DetailedItemLedgerEntryDto.Id), ct,
            EntityLoader.Asc(nameof(DetailedItemLedgerEntryDto.Date)), EntityLoader.Asc(nameof(DetailedItemLedgerEntryDto.CreatedAt)));
    }

    public Task<LoadResult> LoadCommercialTradeAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q);
        return ReportLoader.LoadAsync(CommercialTradeQuery(q), options, nameof(CommercialTradeRowDto.Id), ct, EntityLoader.Asc(nameof(CommercialTradeRowDto.Date)));
    }

    private static string BusinessActivityType(ReportQueryDto q)
    {
        var activity = string.IsNullOrWhiteSpace(q.ActivityType) ? "all" : q.ActivityType.Trim().ToLowerInvariant();
        if (activity is not ("all" or "sales" or "purchases" or "vouchers"))
            throw new ValidationFailedException("نوع النشاط التجاري غير معروف.");
        return activity;
    }

    private (IQueryable<BusinessActivityRowDto> Invoices, IQueryable<BusinessActivityRowDto> Vouchers) BusinessActivityQueries(ReportQueryDto q, string activity)
    {
        if (q.WarehouseId is { } site) _db.EnsureWarehouseAllowed(site);

        var includeSales = activity is "all" or "sales";
        var includePurchases = activity is "all" or "purchases";
        var end = q.EndExclusive();
        var moduleScope = ReportModuleScope.Normalize(q.Module);
        var users = _db.Set<User>().AsNoTracking();
        var warehouses = _db.Set<Warehouse>().AsNoTracking();
        var centers = _db.Set<CostCenter>().AsNoTracking();

        IQueryable<BusinessActivityRowDto> invoices = _db.Set<InvoiceBase>().AsNoTracking()
            .Where(i => i.Status == "posted"
                && ((includeSales && (i.Kind == InvoiceKind.Sales || i.Kind == InvoiceKind.SalesReturn))
                    || (includePurchases && (i.Kind == InvoiceKind.Purchase || i.Kind == InvoiceKind.PurchaseReturn))))
            .Where(i => !q.DateFrom.HasValue || i.IssueDate >= q.DateFrom.Value)
            .Where(i => !end.HasValue || i.IssueDate < end.Value)
            .Where(i => !q.WarehouseId.HasValue || i.WarehouseId == q.WarehouseId.Value)
            .Where(i => moduleScope == null || moduleScope.Contains(i.Module))
            .Select(i => new
            {
                i,
                Sign = i.IsReturn || i.Kind == InvoiceKind.SalesReturn || i.Kind == InvoiceKind.PurchaseReturn || i.InvoiceType == InvoiceType.CreditNote ? -1m : 1m,
                UserName = users.Where(u => u.Id == (i.AssignedToUserId ?? i.CreatedByUserId)).Select(u => u.Name).FirstOrDefault(),
                CostCenterNameAr = centers.Where(c => c.Id == i.CostCenterId).Select(c => c.NameAr).FirstOrDefault(),
                CostCenterNameEn = centers.Where(c => c.Id == i.CostCenterId).Select(c => c.NameEn).FirstOrDefault(),
                SiteNameAr = warehouses.Where(w => w.Id == i.WarehouseId).Select(w => w.NameAr).FirstOrDefault(),
                SiteNameEn = warehouses.Where(w => w.Id == i.WarehouseId).Select(w => w.NameEn).FirstOrDefault(),
            })
            .Select(x => new BusinessActivityRowDto
            {
                Id = x.i.Id, DocumentNumber = x.i.InvoiceNumber, Date = x.i.IssueDate,
                Kind = x.i.Kind, InvoiceType = x.i.InvoiceType, VoucherType = (VoucherType?)null,
                Description = x.i.ReturnReason ?? x.i.Notes ?? string.Empty,
                Amount = x.Sign * x.i.Subtotal * (x.i.ExchangeRate <= 0 ? 1m : x.i.ExchangeRate),
                VatAmount = x.Sign * x.i.VatTotal * (x.i.ExchangeRate <= 0 ? 1m : x.i.ExchangeRate),
                TotalAmount = x.Sign * x.i.GrandTotal * (x.i.ExchangeRate <= 0 ? 1m : x.i.ExchangeRate),
                CurrencyCode = x.i.CurrencyCode, ExchangeRate = x.i.ExchangeRate, PartyName = x.i.PartyName,
                WarehouseNameAr = x.i.WarehouseName ?? x.SiteNameAr, WarehouseNameEn = x.SiteNameEn,
                UserName = x.UserName, CostCenterNameAr = x.CostCenterNameAr, CostCenterNameEn = x.CostCenterNameEn,
            });

        IQueryable<BusinessActivityRowDto> vouchers = _db.Set<Voucher>().AsNoTracking()
            .Where(v => v.JournalEntryId != null)
            .Where(v => !q.DateFrom.HasValue || v.Date >= q.DateFrom.Value)
            .Where(v => !end.HasValue || v.Date < end.Value)
            .Where(v => !q.WarehouseId.HasValue || v.WarehouseId == q.WarehouseId.Value)
            .Where(v => moduleScope == null || moduleScope.Contains(v.Module))
            .Select(v => new BusinessActivityRowDto
            {
                Id = v.Id, DocumentNumber = v.VoucherNumber, Date = v.Date,
                Kind = (InvoiceKind?)null, InvoiceType = (InvoiceType?)null, VoucherType = v.Type,
                Description = v.Notes,
                Amount = v.Amount - v.VatAmount, VatAmount = v.VatAmount, TotalAmount = v.Amount,
                // السند بالعملة الأساسية (بلا عملة خاصة): القيم الافتراضية نفسها في BusinessActivityRowDto
                CurrencyCode = "SAR", ExchangeRate = 1m, PartyName = v.PartyName,
                WarehouseNameAr = warehouses.Where(w => w.Id == v.WarehouseId).Select(w => w.NameAr).FirstOrDefault(),
                WarehouseNameEn = warehouses.Where(w => w.Id == v.WarehouseId).Select(w => w.NameEn).FirstOrDefault(),
                UserName = users.Where(u => u.Id == (v.AssignedToUserId ?? v.CreatedByUserId)).Select(u => u.Name).FirstOrDefault(),
                CostCenterNameAr = centers.Where(c => c.Id == v.CostCenterId).Select(c => c.NameAr).FirstOrDefault(),
                CostCenterNameEn = centers.Where(c => c.Id == v.CostCenterId).Select(c => c.NameEn).FirstOrDefault(),
            });

        return (invoices, vouchers);
    }

    public async Task<LoadResult> LoadBusinessActivityAsync(ReportQueryDto q, DataSourceLoadOptions options, CancellationToken ct = default)
    {
        ValidatePeriod(q);
        var activity = BusinessActivityType(q);
        var (invoices, vouchers) = BusinessActivityQueries(q, activity);
        var sort = EntityLoader.Desc(nameof(BusinessActivityRowDto.Date));
        var key = nameof(BusinessActivityRowDto.Id);

        // نوع واحد: استعلام SQL مباشر (فلترة وفرز وترقيم وملخصات في القاعدة)
        if (activity == "vouchers") return await ReportLoader.LoadAsync(vouchers, options, key, ct, sort);
        if (activity != "all") return await ReportLoader.LoadAsync(invoices, options, key, ct, sort);

        // «الجميع»: لا يُدمج الطرفان بـ UNION ALL في SQL؛ الأعمدة الثابتة في كل طرف (أنواع الفاتورة/السند الفارغة،
        // سعر الصرف والعملة) لا تحمل نوع العمود المقابل فيفشل قراءة الصفوف. يُحمَّل كل طرف (المقيّد بالفترة والموقع)
        // ثم تُطبَّق خيارات الشبكة على القائمة المدمجة.
        var rows = await invoices.ToListAsync(ct);
        rows.AddRange(await vouchers.ToListAsync(ct));
        return await ReportLoader.LoadAsync(rows.AsQueryable(), options, key, ct, sort);
    }
}
