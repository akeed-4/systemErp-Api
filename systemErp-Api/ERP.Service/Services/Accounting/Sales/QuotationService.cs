using ERP.Core.Contracts.Accounting;
using ERP.Service.Data;
using ERP.Service.Services.Shared;

namespace ERP.Service.Services.Accounting;

public class QuotationService : CrudService<Quotation, QuotationDto, CreateQuotationDto, UpdateQuotationDto>, IQuotationService
{
    private readonly INumberSequenceService _numbers;
    private readonly ISalesInvoiceService _sales;
    private readonly IPurchaseInvoiceService _purchases;
    private readonly ICommercialOrderService _orders;

    public QuotationService(ErpDbContext db, INumberSequenceService numbers, ISalesInvoiceService sales, IPurchaseInvoiceService purchases, ICommercialOrderService orders) : base(db)
    {
        _numbers = numbers; _sales = sales; _purchases = purchases; _orders = orders;
    }

    protected override string Label => Messages.LabelQuotation;
    protected override bool Transactional => true;

    protected override IQueryable<Quotation> ApplySearch(IQueryable<Quotation> q, string t)
        => q.Where(x => x.QuotationNumber.Contains(t) || x.PartyName.Contains(t));

    protected override IQueryable<Quotation> ApplyFilters(IQueryable<Quotation> q, PaginationParams p)
        => string.IsNullOrWhiteSpace(p.Status) ? q : q.Where(x => x.Status == p.Status);

    protected override async Task ValidateAsync(CreateQuotationDto d, Quotation? existing, CancellationToken ct)
    {
        // وحدة السطر من وحدات صنفه (تنتقل كما هي إلى الفاتورة أو الأمر عند التحويل)
        await ProductLineUnits.NormalizeAsync(Db, d.Items, i => i.ItemId, i => i.Unit, (i, u) => i.Unit = u, ct, (i, f) => i.UnitFactor = f);
        var errors = new List<string>();
        TradeHelper.RequireParty(d.PartyName, errors);
        if (d.Type is not ("sales_quotation" or "purchase_quotation")) errors.Add(Messages.QuotationTypeValues);
        if (!TradeHelper.QuotationStatuses.Contains(d.Status)) errors.Add(Messages.InvalidStatus);
        if (d.ValidUntil < d.Date) errors.Add(Messages.ValidUntilBeforeQuotationDate);
        if (d.Items.Count == 0) errors.Add(Messages.AtLeastOneItemRequired);
        LineItemRules.Check(d.Items, i => i.ItemId, i => i.ItemName, i => i.Quantity, errors);
        if (d.Status.StartsWith("converted")) errors.Add(Messages.ConvertedStatusSetByConversionOnly);
        if (existing != null && existing.Status.StartsWith("converted")) errors.Add(Messages.CannotEditConvertedQuotation);
        if (existing?.RfqId != null) errors.Add(Messages.RfqLinkedReadOnly);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);
    }

    protected override async Task OnCreatingAsync(Quotation e, CreateQuotationDto d, CancellationToken ct)
    {
        var sales = e.Type == "sales_quotation";
        e.QuotationNumber = await _numbers.AssignAsync(new DocumentNumberRequest
        {
            Key = sales ? "sales_quotation" : "purchase_quotation", DefaultPrefix = sales ? "QT-" : "PQT-",
            WarehouseId = e.WarehouseId, Date = e.Date, ManualNumber = d.QuotationNumber, UserEntered = true,
            Exists = (n, c) => Db.Set<Quotation>().AnyAsync(q => q.QuotationNumber == n, c),
        }, ct);
        await LineDimensions.EnsureAsync(Db, e.Items.Select(i => (i.WarehouseId, i.CostCenterId)), ct);
        Recalculate(e);
    }

    protected override async Task OnUpdatingAsync(Quotation e, UpdateQuotationDto d, CancellationToken ct)
    {
        e.QuotationNumber = Db.Entry(e).OriginalValues.GetValue<string>(nameof(Quotation.QuotationNumber));
        e.ConvertedInvoiceId = Db.Entry(e).OriginalValues.GetValue<Guid?>(nameof(Quotation.ConvertedInvoiceId));
        await LineDimensions.EnsureAsync(Db, e.Items.Select(i => (i.WarehouseId, i.CostCenterId)), ct);
        Recalculate(e);
    }

    protected override Task OnDeletingAsync(Quotation e, CancellationToken ct)
        => e.Status.StartsWith("converted") ? throw new ConflictException(Messages.CannotDeleteConvertedQuotation)
            : e.RfqId != null ? throw new ConflictException(Messages.RfqLinkedReadOnly) : Task.CompletedTask;

    private static void Recalculate(Quotation q)
    {
        var priced = DocumentPricing.Price(q.Items.Select(i => new PricedLineInput(i.Quantity, i.UnitPrice, i.Discount, i.VatRate)).ToList());
        var items = q.Items.ToList();
        for (var i = 0; i < items.Count; i++)
        {
            items[i].TotalBeforeVat = priced.Lines[i].Net; items[i].VatAmount = priced.Lines[i].VatAmount; items[i].TotalAfterVat = priced.Lines[i].Total;
        }
        q.Subtotal = priced.NetTotal; q.DiscountTotal = priced.DiscountTotal; q.VatTotal = priced.VatTotal; q.GrandTotal = priced.GrandTotal;
    }

    /// <summary>ينشئ فاتورة مسودة (لا أثر مالي) يراجعها المستخدم ويرحّلها بتحديد طريقة الدفع.</summary>
    public async Task<InvoiceDto> ConvertToInvoiceAsync(Guid id, CancellationToken ct = default)
        => await new TransactionRunner(Db).RunAsync(async token =>
        {
            var q = await Db.Set<Quotation>().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, token)
                ?? throw new NotFoundException(Messages.QuotationNotFound);
            if (q.Status.StartsWith("converted")) throw new ConflictException(Messages.QuotationAlreadyConverted);
            if (q.Status == "rejected") throw new ConflictException(Messages.CannotConvertRejectedQuotation);
            if (q.RfqId != null) throw new ConflictException(Messages.RfqLinkedReadOnly);

            var sales = q.Type == "sales_quotation";
            var invoice = await (sales ? (ITradeDocumentService)_sales : _purchases).CreateAsync(new CreateInvoiceDto
            {
                Kind = sales ? InvoiceKind.Sales : InvoiceKind.Purchase, SystemGenerated = true, // تحويل: الرقم تلقائي دائماً
                InvoiceType = sales ? TradeHelper.InvoiceTypeFor(q.PartyVatNumber) : InvoiceType.TaxInvoice,
                PartyId = q.PartyId, PartyName = q.PartyName, PartyPhone = q.PartyPhone, PartyEmail = q.PartyEmail, PartyVatNumber = q.PartyVatNumber,
                WarehouseId = q.WarehouseId,
                PaymentMethod = q.PartyId.HasValue ? PaymentMethod.Credit : PaymentMethod.Cash, Status = "draft",
                Notes = $"فاتورة محوّلة من عرض سعر {q.QuotationNumber}",
                ReferenceType = "quotation", ReferenceId = q.Id, ReferenceNumber = q.QuotationNumber,
                Items = q.Items.Select(i => new InvoiceItemDto
                {
                    ItemId = i.ItemId, ItemName = i.ItemName, Sku = i.Sku, Unit = i.Unit, Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice, Discount = i.Discount, VatRate = i.VatRate,
                    WarehouseId = i.WarehouseId, CostCenterId = i.CostCenterId, // موقع السطر ومركزه ينتقلان كما هما
                }).ToList(),
            }, token);

            q.ConvertedInvoiceId = invoice.Id;
            q.Status = "converted_to_invoice";
            await Db.SaveChangesAsync(token);
            return invoice;
        }, ct);

    public async Task<CommercialOrderDto> ConvertToOrderAsync(Guid id, CancellationToken ct = default)
        => await new TransactionRunner(Db).RunAsync(async token =>
        {
            var q = await Db.Set<Quotation>().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, token)
                ?? throw new NotFoundException(Messages.QuotationNotFound);
            if (q.Status.StartsWith("converted")) throw new ConflictException(Messages.QuotationAlreadyConverted);
            if (q.Status == "rejected") throw new ConflictException(Messages.CannotConvertRejectedQuotation);
            if (q.RfqId != null) throw new ConflictException(Messages.RfqLinkedReadOnly);

            var order = await _orders.CreateAsync(new CreateCommercialOrderDto
            {
                SystemGenerated = true, // أمر محوَّل من عرض سعر: ترقيمه تلقائي
                Type = q.Type == "sales_quotation" ? "sales_order" : "purchase_order",
                PartyId = q.PartyId, PartyName = q.PartyName, PartyPhone = q.PartyPhone, PartyVatNumber = q.PartyVatNumber,
                WarehouseId = q.WarehouseId,
                OrderDate = SaudiTime.Today, ExpectedDeliveryDate = SaudiTime.Today.AddDays(7), PaymentTerms = q.PaymentTerms,
                Status = "draft", Notes = $"أمر محوّل من عرض سعر {q.QuotationNumber}",
                Items = q.Items.Select(i => new CommercialOrderItemDto
                {
                    ItemId = i.ItemId, ItemName = i.ItemName, Sku = i.Sku, Unit = i.Unit, Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice, Discount = i.Discount, VatRate = i.VatRate,
                    WarehouseId = i.WarehouseId, CostCenterId = i.CostCenterId, // موقع السطر ومركزه ينتقلان كما هما
                }).ToList(),
            }, token);
            q.Status = "converted_to_order";
            await Db.SaveChangesAsync(token);
            return order;
        }, ct);
}
