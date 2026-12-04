using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;

namespace ERP.Service.Services.Shared;

/// <summary>
/// مستند تحويل المخزون: يتحقق من الموقعين والأصناف ثم ينقل كل سطر عبر محرك المخزون في معاملة واحدة.
/// التكلفة موحّدة على مستوى المنشأة فالتحويل لا يغيّر قيمة المخزون؛ ولا قيد له إلا بين موقعين بحسابي مخزون مختلفين.
/// </summary>
public class StockTransferService : IStockTransferService
{
    private readonly ErpDbContext _db;
    private readonly IInventoryService _inventory;
    private readonly INumberSequenceService _numbers;
    private readonly ITransactionRunner _tx;
    private readonly IAuditService _audit;
    private readonly IAccountingPostingService _posting;

    public StockTransferService(ErpDbContext db, IInventoryService inventory, INumberSequenceService numbers, ITransactionRunner tx, IAuditService audit,
        IAccountingPostingService posting)
    {
        _db = db; _inventory = inventory; _numbers = numbers; _tx = tx; _audit = audit; _posting = posting;
    }

    public Task<StockTransferDto> CreateAsync(CreateStockTransferDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            if (r.FromWarehouseId == r.ToWarehouseId) throw new ValidationFailedException(Messages.TransferWarehousesMustDiffer);
            LineItemRules.EnsureItems(r.Items, i => i.ItemId, i => i.Quantity);
            if (r.Items.Count == 0 || r.Items.Any(i => i.Quantity <= 0)) throw new ValidationFailedException(Messages.TransferRequiresItems);

            var from = await WarehouseStocks.ResolveAsync(_db, r.FromWarehouseId, token);
            var to = await WarehouseStocks.ResolveAsync(_db, r.ToWarehouseId, token);
            if (to.Status != "active") throw new ValidationFailedException(Messages.WarehouseInactive);

            var ids = r.Items.Select(i => i.ItemId).Distinct().ToList();
            var products = await _db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, token);

            var transfer = new StockTransfer
            {
                TransferNumber = await _numbers.AssignAsync(new DocumentNumberRequest
                {
                    Key = "stock_transfer", DefaultPrefix = "TRF-", WarehouseId = from.Id, Date = r.Date, // الموقع المحوَّل منه
                    ManualNumber = r.TransferNumber, UserEntered = true,
                    Exists = (n, c) => _db.Set<StockTransfer>().AnyAsync(x => x.TransferNumber == n, c),
                }, token),
                Date = r.Date ?? SaudiTime.Today, Notes = r.Notes,
                FromWarehouseId = from.Id, FromWarehouseName = from.NameAr, ToWarehouseId = to.Id, ToWarehouseName = to.NameAr,
            };
            // وحدة كل سطر ومعاملها من وحدات الصنف (الفارغة = الأساسية)؛ المخزون يتحرك بالكمية × المعامل
            var units = await ProductLineUnits.ResolveAsync(_db, r.Items.Select(i => (i.ItemId, i.Unit)).ToList(), token, use: LineUnitUse.Stock);
            var lines = r.Items.Select((i, n) => (Item: i, Unit: units[n].Unit ?? products.GetValueOrDefault(i.ItemId)?.Unit, Factor: units[n].Factor)).ToList();
            // سطر واحد لكل صنف وتشغيلة ووحدة: تكرارها يُجمع (التشغيلة الفارغة = الأقرب انتهاءً)
            foreach (var line in lines.GroupBy(l => (l.Item.ItemId, l.Item.ItemBatchId, l.Unit, l.Factor)))
            {
                var product = products.GetValueOrDefault(line.Key.ItemId) ?? throw new NotFoundException(Messages.ProductNotFound);
                transfer.Items.Add(new StockTransferItem
                {
                    ItemId = product.Id, Sku = product.Sku, ItemName = product.NameAr, Unit = line.Key.Unit ?? product.Unit,
                    UnitFactor = line.Key.Factor > 0 ? line.Key.Factor : 1m, Quantity = line.Sum(l => l.Item.Quantity),
                    ItemBatchId = product.TracksLots ? line.Key.ItemBatchId : null,
                });
            }
            _db.Add(transfer);
            await _db.SaveChangesAsync(token);

            foreach (var item in transfer.Items)
            {
                var moved = await _inventory.TransferAsync(new TransferStockDto
                {
                    ItemId = item.ItemId, FromWarehouseId = from.Id, ToWarehouseId = to.Id, Quantity = BaseQuantity(item), Date = transfer.Date,
                    ReferenceNumber = transfer.TransferNumber, SourceId = transfer.Id, Notes = $"تحويل من {from.NameAr} إلى {to.NameAr}",
                    ItemBatchId = item.ItemBatchId, SourceLineId = item.Id,
                }, token);
                // ما نُقل فعلاً للعرض والطباعة: التشغيلة أو ملخص التوزيع
                if (moved.Count > 0)
                {
                    item.BatchNumber = ItemBatches.Summary(moved.Select(a => (a.BatchNumber, a.ExpiryDate, a.Quantity)));
                    item.ExpiryDate = moved.Min(a => a.ExpiryDate);
                }
            }
            await _db.SaveChangesAsync(token);

            await PostValueAsync(transfer, from, to, token);
            await _audit.LogAsync("create", nameof(StockTransfer), transfer.Id.ToString(), $"{transfer.TransferNumber}: {from.NameAr} ← {to.NameAr}", token);
            return Map(transfer);
        }, ct);

    public const string SourceType = "stock_transfer";

    /// <summary>
    /// موقعان بحسابي مخزون مختلفين: القيمة تنتقل بقيد (الكمية × متوسط التكلفة الموحّد) مدين حساب المستلم / دائن حساب المرسل.
    /// الجرد الدوري لا يحرّك حساب المخزون داخل الفترة: بضاعة آخر المدة تُوزَّع على حسابات المواقع.
    /// </summary>
    private async Task PostValueAsync(StockTransfer transfer, Warehouse from, Warehouse to, CancellationToken ct)
    {
        var accounts = await PostingAccounts.SettingsAsync(_db, ct);
        if (accounts.IsPeriodic(transfer.Date)) return;
        var source = AccountRef.Of(from.InventoryAccountCode, from.InventoryAccountId) ?? accounts.InventoryRef();
        var target = AccountRef.Of(to.InventoryAccountCode, to.InventoryAccountId) ?? accounts.InventoryRef();
        if (source.SameAs(target)) return;

        var ids = transfer.Items.Select(i => i.ItemId).ToList();
        var costs = await _db.Set<Product>().AsNoTracking().Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.AverageCost, ct);
        var value = DocumentPricing.Round(transfer.Items.Sum(i => BaseQuantity(i) * costs[i.ItemId]));
        if (value == 0) return;
        await DefaultAccounts.EnsureAsync(_db, ct, source.Code, target.Code);
        var description = $"تحويل مخزون {transfer.TransferNumber}: {from.NameAr} ← {to.NameAr}";
        await _posting.PostAsync(new GenericPostingRequest
        {
            Date = transfer.Date, Description = description, SourceType = SourceType, SourceId = transfer.Id, SourceNumber = transfer.TransferNumber, WarehouseId = transfer.FromWarehouseId,
            Lines = new() { new(target, value, 0, description), new(source, 0, value, description) },
        }, ct);
    }

    public async Task<StockTransferDto> GetAsync(Guid id, CancellationToken ct = default)
        => Map(await _db.Set<StockTransfer>().AsNoTracking().Include(t => t.Items).FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException(Messages.StockTransferNotFound));

    public async Task<PagedResult<StockTransferDto>> ListAsync(PaginationParams p, CancellationToken ct = default)
    {
        var q = _db.Set<StockTransfer>().AsNoTracking().AsQueryable();
        if (p.StartDate.HasValue) q = q.Where(t => t.Date >= p.StartDate);
        if (p.EndDate.HasValue) q = q.Where(t => t.Date <= p.EndDate);
        if (!string.IsNullOrWhiteSpace(p.SearchTerm))
        {
            var term = p.SearchTerm.Trim();
            q = q.Where(t => t.TransferNumber.Contains(term) || t.FromWarehouseName.Contains(term) || t.ToWarehouseName.Contains(term));
        }
        var total = await q.CountAsync(ct);
        var items = await q.Include(t => t.Items).OrderByDescending(t => t.Date).ThenByDescending(t => t.CreatedAt)
            .Skip((p.NormalizedPage - 1) * p.NormalizedSize).Take(p.NormalizedSize).ToListAsync(ct);
        return new PagedResult<StockTransferDto>
        {
            Items = items.Select(Map).ToList(), TotalCount = total, PageNumber = p.NormalizedPage, PageSize = p.NormalizedSize,
        };
    }

    /// <summary>كمية السطر بالوحدة الأساسية (السطور القديمة بمعامل 1).</summary>
    private static decimal BaseQuantity(StockTransferItem i) => Math.Round(i.Quantity * (i.UnitFactor > 0 ? i.UnitFactor : 1m), 4);

    private static StockTransferDto Map(StockTransfer t) => new()
    {
        Id = t.Id, CreatedAt = t.CreatedAt, TransferNumber = t.TransferNumber, Date = t.Date, Notes = t.Notes,
        FromWarehouseId = t.FromWarehouseId, FromWarehouseName = t.FromWarehouseName, ToWarehouseId = t.ToWarehouseId, ToWarehouseName = t.ToWarehouseName,
        Items = t.Items.OrderBy(i => i.Sku).Select(i => new StockTransferItemDto
        {
            ItemId = i.ItemId, Sku = i.Sku, ItemName = i.ItemName, Unit = i.Unit, UnitFactor = i.UnitFactor, Quantity = i.Quantity,
            ItemBatchId = i.ItemBatchId, BatchNumber = i.BatchNumber, ExpiryDate = i.ExpiryDate,
        }).ToList(),
    };
}
