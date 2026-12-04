using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class CommercialOrderService : CrudService<CommercialOrder, CommercialOrderDto, CreateCommercialOrderDto, UpdateCommercialOrderDto>, ICommercialOrderService
{
    private readonly INumberSequenceService _numbers;
    private readonly ISalesInvoiceService _sales;
    private readonly IPurchaseInvoiceService _purchases;

    public CommercialOrderService(ErpDbContext db, INumberSequenceService numbers, ISalesInvoiceService sales, IPurchaseInvoiceService purchases) : base(db)
    {
        _numbers = numbers; _sales = sales; _purchases = purchases;
    }

    protected override string Label => Messages.LabelOrder;
    protected override bool Transactional => true;

    protected override IQueryable<CommercialOrder> ApplySearch(IQueryable<CommercialOrder> q, string t)
        => q.Where(x => x.OrderNumber.Contains(t) || x.PartyName.Contains(t));

    protected override IQueryable<CommercialOrder> ApplyFilters(IQueryable<CommercialOrder> q, PaginationParams p)
        => string.IsNullOrWhiteSpace(p.Status) ? q : q.Where(x => x.Status == p.Status);

    /// <summary>الاتفاقيات التي تغيّر استهلاكها بهذا الطلب (القديمة والجديدة) ليُعاد احتسابها بعد الحفظ.</summary>
    private readonly HashSet<Guid> _touchedAgreements = new();

    protected override async Task ValidateAsync(CreateCommercialOrderDto d, CommercialOrder? existing, CancellationToken ct)
    {
        // وحدة السطر ومعاملها من وحدات صنفه (كعرض السعر؛ تنتقل إلى الفاتورة عند التحويل)
        await ProductLineUnits.NormalizeAsync(Db, d.Items, i => i.ItemId, i => i.Unit, (i, u) => i.Unit = u, ct, (i, f) => i.UnitFactor = f);
        var errors = new List<string>();
        TradeHelper.RequireParty(d.PartyName, errors);
        if (d.Type is not ("sales_order" or "purchase_order")) errors.Add(Messages.OrderTypeValues);
        if (!TradeHelper.OrderStatuses.Contains(d.Status)) errors.Add(Messages.InvalidStatus);
        if (d.ExpectedDeliveryDate < d.OrderDate) errors.Add(Messages.ExpectedDeliveryBeforeOrderDate);
        if (d.Items.Count == 0) errors.Add(Messages.AtLeastOneItemRequired);
        LineItemRules.Check(d.Items, i => i.ItemId, i => i.ItemName, i => i.Quantity, errors);
        if (existing?.ConvertedInvoiceId != null) errors.Add(Messages.CannotEditInvoicedOrder);
        // وحدة السطر من وحدات صنفه (تنتقل إلى الفاتورة وسندات الاستلام). الاستلام والاتفاقيات تجمع كمية الصنف في الأمر، فالصنف
        // بوحدة واحدة في الأمر، وأمر الاتفاقية بالوحدة الأساسية (كميات الاتفاقية بها)
        var units = await ProductLineUnits.ResolveAsync(Db, d.Items.Select(i => (i.ItemId, (string?)i.Unit)).ToList(), ct, unlinkedAsBase: true);
        for (var i = 0; i < d.Items.Count; i++)
            if (units[i].Unit is { } code) d.Items[i].Unit = code;
        foreach (var g in d.Items.Select((item, i) => (item, units[i].Factor, Linked: units[i].Unit != null))
                     .Where(x => x.Linked).GroupBy(x => x.item.ItemId))
            if (g.Select(x => x.Factor).Distinct().Count() > 1)
                errors.Add(string.Format(Messages.OrderItemMixedUnits, g.First().item.ItemName));
        if (d.AgreementId.HasValue && d.Items.Where((_, i) => units[i].Factor != 1m).FirstOrDefault() is { } alt)
            errors.Add(string.Format(Messages.AgreementOrderBaseUnitOnly, alt.ItemName));
        // أمر من ترسية طلب عروض أو عليه سندات استلام: أسعاره وكمياته أساس الاستلام والفوترة الجزئية
        if (existing != null && (existing.RfqId != null || await Db.Set<DeliveryNote>().AnyAsync(n => n.PurchaseOrderId == existing.Id, ct)))
            errors.Add(Messages.RfqLinkedReadOnly);
        if (errors.Count == 0 && d.AgreementId.HasValue) await ValidateAgainstAgreementAsync(d, existing?.Id, errors, ct);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);
    }

    /// <summary>بنود الأمر ضمن بنود الاتفاقية وحدودها، ولا تتجاوز الرصيد المتبقي عند الاعتماد.</summary>
    private async Task ValidateAgainstAgreementAsync(CreateCommercialOrderDto d, Guid? orderId, List<string> errors, CancellationToken ct)
    {
        var agreement = await Db.Set<Agreement>().AsNoTracking().Include(a => a.Items).FirstOrDefaultAsync(a => a.Id == d.AgreementId, ct);
        if (agreement == null) { errors.Add(Messages.AgreementNotFound); return; }
        if (agreement.Status != "active") errors.Add(Messages.AgreementNotActive);
        if ((d.Type == "sales_order") != (agreement.Type == "sales")) errors.Add(Messages.OrderTypeMismatchAgreement);
        var used = AgreementUsage.IsConsuming(d.Status)
            ? await AgreementUsage.UsedByItemAsync(Db, agreement.Id, orderId, ct)
            : new Dictionary<Guid, decimal>();
        foreach (var line in d.Items.GroupBy(i => i.ItemId))
        {
            var term = agreement.Items.FirstOrDefault(i => i.ItemId == line.Key && i.Status == "active");
            var name = line.First().ItemName;
            if (term == null) { errors.Add(string.Format(Messages.ItemNotInAgreement, name)); continue; }
            var qty = line.Sum(i => i.Quantity);
            if (qty < term.MinQuantity || (term.MaxQuantity > 0 && qty > term.MaxQuantity))
                errors.Add(string.Format(Messages.QtyOutsideAgreementLimits, name, term.MinQuantity, (term.MaxQuantity > 0 ? term.MaxQuantity.ToString("0.####") : Messages.NoLimit)));
            var remaining = term.Quantity - used.GetValueOrDefault(line.Key);
            if (AgreementUsage.IsConsuming(d.Status) && qty > remaining)
                errors.Add(string.Format(Messages.QtyExceedsAgreementRemaining, name, remaining));
        }
    }

    protected override async Task OnCreatingAsync(CommercialOrder e, CreateCommercialOrderDto d, CancellationToken ct)
    {
        e.OrderNumber = await _numbers.AssignAsync(new DocumentNumberRequest
        {
            Key = e.Type, DefaultPrefix = e.Type == "sales_order" ? "SO-" : "PO-", WarehouseId = e.WarehouseId, Date = e.OrderDate,
            ManualNumber = d.OrderNumber, UserEntered = !d.SystemGenerated,
            Exists = (n, c) => Db.Set<CommercialOrder>().AnyAsync(o => o.OrderNumber == n, c),
        }, ct);
        await StampAgreementAsync(e, ct);
        await LineDimensions.EnsureAsync(Db, e.Items.Select(i => (i.WarehouseId, i.CostCenterId)), ct);
        Recalculate(e);
    }

    protected override async Task OnUpdatingAsync(CommercialOrder e, UpdateCommercialOrderDto d, CancellationToken ct)
    {
        e.OrderNumber = Db.Entry(e).OriginalValues.GetValue<string>(nameof(CommercialOrder.OrderNumber));
        e.ConvertedInvoiceId = Db.Entry(e).OriginalValues.GetValue<Guid?>(nameof(CommercialOrder.ConvertedInvoiceId));
        if (Db.Entry(e).OriginalValues.GetValue<Guid?>(nameof(CommercialOrder.AgreementId)) is { } previous) _touchedAgreements.Add(previous);
        await StampAgreementAsync(e, ct);
        await LineDimensions.EnsureAsync(Db, e.Items.Select(i => (i.WarehouseId, i.CostCenterId)), ct);
        Recalculate(e);
    }

    private async Task StampAgreementAsync(CommercialOrder e, CancellationToken ct)
    {
        e.AgreementNumber = e.AgreementId.HasValue
            ? await Db.Set<Agreement>().Where(a => a.Id == e.AgreementId).Select(a => a.AgreementNumber).FirstOrDefaultAsync(ct)
            : null;
        if (e.AgreementId is { } id) _touchedAgreements.Add(id);
    }

    protected override async Task OnDeletingAsync(CommercialOrder e, CancellationToken ct)
    {
        if (e.ConvertedInvoiceId != null) throw new ConflictException(Messages.CannotDeleteInvoicedOrder);
        if (await Db.Set<DeliveryNote>().AnyAsync(n => n.PurchaseOrderId == e.Id, ct)) throw new ConflictException(Messages.OrderHasReceipts);
        if (e.RfqId != null) throw new ConflictException(Messages.RfqLinkedReadOnly);
        if (e.AgreementId is { } id) _touchedAgreements.Add(id);
    }

    protected override Task OnCreatedAsync(CommercialOrder e, CancellationToken ct) => RefreshTouchedAgreementsAsync(ct);
    protected override Task OnUpdatedAsync(CommercialOrder e, CancellationToken ct) => RefreshTouchedAgreementsAsync(ct);
    protected override Task OnDeletedAsync(CommercialOrder e, CancellationToken ct) => RefreshTouchedAgreementsAsync(ct);

    private async Task RefreshTouchedAgreementsAsync(CancellationToken ct)
    {
        foreach (var id in _touchedAgreements) await AgreementUsage.RefreshAsync(Db, id, ct);
        _touchedAgreements.Clear();
    }

    private static void Recalculate(CommercialOrder o)
    {
        var priced = DocumentPricing.Price(o.Items.Select(i => new PricedLineInput(i.Quantity, i.UnitPrice, i.Discount, i.VatRate)).ToList());
        var items = o.Items.ToList();
        for (var i = 0; i < items.Count; i++)
        {
            items[i].TotalBeforeVat = priced.Lines[i].Net; items[i].VatAmount = priced.Lines[i].VatAmount; items[i].TotalAfterVat = priced.Lines[i].Total;
        }
        o.Subtotal = priced.NetTotal; o.VatTotal = priced.VatTotal; o.GrandTotal = priced.GrandTotal;
    }

    public async Task<InvoiceDto> ConvertToInvoiceAsync(Guid id, CancellationToken ct = default)
        => await new TransactionRunner(Db).RunAsync(async token =>
        {
            var o = await Db.Set<CommercialOrder>().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, token)
                ?? throw new NotFoundException(Messages.OrderNotFound);
            if (o.ConvertedInvoiceId != null) throw new ConflictException(Messages.OrderAlreadyConverted);
            if (o.Status is "cancelled" or "draft") throw new ConflictException(Messages.ConfirmOrderFirst);
            // أمر دورة الشراء أو المستلم عليه: يُفوتر من سندات استلامه (جزئياً) لا بتحويل كامل يكرر الكمية
            if (o.RfqId != null || await Db.Set<DeliveryNote>().AnyAsync(n => n.PurchaseOrderId == o.Id, token))
                throw new ConflictException(Messages.OrderInvoicedByReceipts);

            var sales = o.Type == "sales_order";
            var invoice = await (sales ? (ITradeDocumentService)_sales : _purchases).CreateAsync(new CreateInvoiceDto
            {
                Kind = sales ? InvoiceKind.Sales : InvoiceKind.Purchase, SystemGenerated = true, // تحويل: الرقم تلقائي دائماً
                InvoiceType = sales ? TradeHelper.InvoiceTypeFor(o.PartyVatNumber) : InvoiceType.TaxInvoice,
                PartyId = o.PartyId, PartyName = o.PartyName, PartyPhone = o.PartyPhone, PartyVatNumber = o.PartyVatNumber,
                WarehouseId = o.WarehouseId,
                PaymentMethod = o.PartyId.HasValue ? PaymentMethod.Credit : PaymentMethod.Cash, Status = "draft",
                Notes = $"فاتورة محوّلة من أمر {o.OrderNumber}",
                ReferenceType = o.Type, ReferenceId = o.Id, ReferenceNumber = o.OrderNumber,
                Items = o.Items.Select(i => new InvoiceItemDto
                {
                    ItemId = i.ItemId, ItemName = i.ItemName, Sku = i.Sku, Unit = i.Unit, Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice, Discount = i.Discount, VatRate = i.VatRate,
                    WarehouseId = i.WarehouseId, CostCenterId = i.CostCenterId, // موقع السطر ومركزه ينتقلان كما هما
                }).ToList(),
            }, token);
            o.ConvertedInvoiceId = invoice.Id;
            o.Status = "completed";
            await Db.SaveChangesAsync(token);
            return invoice;
        }, ct);
}
