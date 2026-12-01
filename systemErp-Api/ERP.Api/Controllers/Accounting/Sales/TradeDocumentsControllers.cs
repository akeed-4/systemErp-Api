using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Accounting.Sales;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>
/// مستندات التجارة العامة، لكل نوع مساره وجدوله: /sales-invoices، /purchase-invoices، /sales-returns، /purchase-returns.
/// الصلاحية بشاشة النوع (sales / purchases / sales-returns)، والمنطق في خدمة النوع.
/// </summary>
public abstract class TradeDocumentsControllerBase : ErpControllerBase
{
    private readonly ITradeDocumentService _documents;
    private readonly IPermissionService _permissions;
    private readonly string _screen;

    protected TradeDocumentsControllerBase(ITradeDocumentService documents, IPermissionService permissions, string screen)
    {
        _documents = documents; _permissions = permissions; _screen = screen;
    }

    protected async Task Require(ScreenAction action, CancellationToken ct, ScreenAction? legacy = null)
    {
        if (!await _permissions.HasPermissionAsync(_screen, action, legacy, ct)) throw new ForbiddenException();
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PaginationParams q, CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        return Success(await _documents.ListAsync(q, ct));
    }

    /// <summary>القائمة بخيارات DevExtreme (filter/sort/skip/take/totalSummary) وتُعيد <c>LoadResult</c> مباشرة دون مغلّف ApiResponse.</summary>
    [HttpGet("load")]
    public async Task<IActionResult> Load(DataSourceLoadOptions loadOptions, CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        return Ok(await _documents.LoadAsync(loadOptions, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var document = await _documents.GetAsync(id, ct);
        await Require(ScreenAction.View, ct);
        return Success(document);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateInvoiceDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Create, ct);
        // سياسات الاعتماد تنطبق على كل إنشاء من الواجهة أياً كان المستخدم أو الشاشة؛ الإنشاء الداخلي (نقطة البيع، العقود) لا يمر من هنا
        dto.ApplyApprovalPolicy = true;
        var created = await _documents.CreateAsync(dto, ct);
        return Created($"{Request.Path}/{created.Id}", ApiResponse<InvoiceDto>.Ok(created, Messages.InvoiceCreated).WithStatus(201));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateInvoiceDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Edit, ct);
        return Success(await _documents.UpdateAsync(id, dto, ct), Messages.InvoiceUpdated);
    }

    [HttpPost("{id:guid}/post")]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct)
    {
        await _documents.GetAsync(id, ct); // غير موجود في جدول هذا النوع ← 404
        await Require(ScreenAction.Post, ct, ScreenAction.Edit);
        var result = await _documents.PostDraftAsync(id, ct);
        return Success(result, result.Status == "posted" ? Messages.InvoicePosted : Messages.InvoiceSentForApproval);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _documents.GetAsync(id, ct);
        await Require(ScreenAction.Delete, ct);
        await _documents.DeleteAsync(id, ct);
        return Success(Messages.InvoiceDeleted);
    }

    /// <summary>معاينة القيد المحاسبي (مخزون، تكلفة إيرادات، ضريبة، دفع/ذمم) قبل الحفظ أو الترحيل — بلا أي أثر.</summary>
    [HttpPost("PreviewJournal")]
    public async Task<IActionResult> PreviewJournal([FromBody] CreateInvoiceDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        return Success(await _documents.PreviewJournalAsync(dto, ct));
    }

    [HttpGet("{id:guid}/journal")]
    public async Task<IActionResult> Journal(Guid id, CancellationToken ct)
    {
        await _documents.GetAsync(id, ct);
        await Require(ScreenAction.View, ct);
        return Success(await _documents.GetJournalAsync(id, ct));
    }

    [HttpPost("{id:guid}/SubmitZatca")]
    public async Task<IActionResult> SubmitZatca(Guid id, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync("zatca", ScreenAction.Edit, ct)) throw new ForbiddenException();
        return Success(await _documents.SubmitToZatcaAsync(id, ct));
    }
}

/// <summary>مرتجعات التجارة العامة: إنشاء المرتجع من فاتورة أصلية مرحّلة إضافة إلى عمليات المستند.</summary>
public abstract class TradeReturnsControllerBase : TradeDocumentsControllerBase
{
    private readonly ITradeReturnService _returns;

    protected TradeReturnsControllerBase(ITradeReturnService returns, IPermissionService permissions, string screen)
        : base(returns, permissions, screen) => _returns = returns;

    /// <summary>مرتجع كلي أو جزئي لفاتورة مرحّلة (إشعار دائن/مدين).</summary>
    [HttpPost("from-invoice")]
    public async Task<IActionResult> CreateFromInvoice([FromBody] CreateReturnInvoiceRequestDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Create, ct);
        return Success(await _returns.CreateFromInvoiceAsync(dto, ct), Messages.ReturnCreated);
    }

    /// <summary>
    /// تعديل مرتجع مرحّل لم يُرسل للهيئة (أو رفضته) بطلب الإنشاء نفسه: يُعاد بناؤه من أصله، ويُعكس أثره ويُرحَّل برقمه وقيده.
    /// الحذف بـ DELETE {id} (يُعكس قيده وحركاته). المرسل للهيئة يرفضه الخادم.
    /// </summary>
    /// <summary>مدة الإرجاع من إعدادات المنشأة (لتمييز الفواتير المنتهية في شاشة المرتجع)؛ days = null بلا حد.</summary>
    [HttpGet("return-period")]
    public async Task<IActionResult> ReturnPeriod(CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        return Success(new { days = await _returns.ReturnPeriodDaysAsync(ct) });
    }

    [HttpPut("{id:guid}/return")]
    public async Task<IActionResult> UpdateReturn(Guid id, [FromBody] CreateReturnInvoiceRequestDto dto, CancellationToken ct)
    {
        await _returns.GetAsync(id, ct); // غير موجود في جدول هذا النوع ← 404
        await Require(ScreenAction.Edit, ct);
        return Success(await _returns.UpdateReturnAsync(id, dto, ct), Messages.InvoiceUpdated);
    }

    /// <summary>معاينة المرتجع قبل إصداره: الأصل، المتبقي من كل صنف، وتسعير المختار بلا أي أثر.</summary>
    [HttpPost("return-preview")]
    public async Task<IActionResult> PreviewReturn([FromBody] CreateReturnInvoiceRequestDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Create, ct);
        return Success(await _returns.PreviewReturnAsync(dto, ct));
    }
}

[Route("api/v1/sales-invoices"), ScopedRecord("sales-invoice")]
[RequireModule(PlatformModules.Accounting, PlatformModules.Pos)]
public class SalesInvoicesController : TradeDocumentsControllerBase
{
    private readonly ISalesInvoiceService _invoices;
    private readonly IPermissionService _permissions;
    private readonly IZatcaSubmissionScheduler _scheduler;
    public SalesInvoicesController(ISalesInvoiceService service, IPermissionService permissions, IZatcaSubmissionScheduler scheduler)
        : base(service, permissions, "sales")
    {
        _invoices = service;
        _permissions = permissions;
        _scheduler = scheduler;
    }

    [HttpPost("zatca/schedule")]
    public async Task<IActionResult> ScheduleZatca([FromBody] ZatcaScheduleRequestDto request, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync("zatca", ScreenAction.Edit, ct)) throw new ForbiddenException();
        return Success(await _scheduler.ScheduleAsync(request, ct));
    }

    [HttpPost("zatca/send-selected")]
    public async Task<IActionResult> SendSelectedToZatca([FromBody] ZatcaBatchSendRequestDto request, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync("zatca", ScreenAction.Edit, ct)) throw new ForbiddenException();
        var ids = request.InvoiceIds.Distinct().ToList();
        if (ids.Count is < 1 or > 100 || ids.Any(id => id == Guid.Empty))
            throw new ValidationFailedException("Select between 1 and 100 valid invoices.");
        var results = new List<ZatcaSubmitResultDto>(ids.Count);
        foreach (var id in ids)
        {
            await _permissions.EnsureRecordInScopeAsync("sales-invoice", id, ct);
            results.Add(await _invoices.SubmitToZatcaAsync(id, ct));
        }
        return Success(results);
    }

    /// <summary>تغيير مراكز التكلفة بعد الترحيل (ولو بعد الهيئة): الأبعاد فقط؛ صلاحية التعديل وتعيين المراكز.</summary>
    [HttpPut("{id:guid}/cost-centers")]
    public async Task<IActionResult> ReassignCostCenters(Guid id, [FromBody] ReassignInvoiceCostCentersDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Edit, ct);
        return Success(await _invoices.ReassignCostCentersAsync(id, dto, ct), Messages.InvoiceUpdated);
    }

    /// <summary>التعديل المسموح بعد الترحيل والإرسال للهيئة: البائع ومراكز التكلفة وموقع الصرف وفق الضوابط المخزنية؛ صلاحية التعديل.</summary>
    [HttpPut("{id:guid}/amend")]
    public async Task<IActionResult> AmendPosted(Guid id, [FromBody] AmendPostedSalesInvoiceDto dto, CancellationToken ct)
    {
        await Require(ScreenAction.Edit, ct);
        return Success(await _invoices.AmendPostedAsync(id, dto, ct), Messages.InvoiceUpdated);
    }

    /// <summary>البائعون المتاحون لفاتورة البيع (موظفون نشطون برمزهم واسمهم)، بصلاحية عرض المبيعات لا الموارد البشرية.</summary>
    [HttpGet("sellers")]
    public async Task<IActionResult> Sellers(CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        return Success(await _invoices.SellerOptionsAsync(ct));
    }

    /// <summary>العميل النقدي المتكرر: بياناته من آخر فاتورة بيع (أو بطاقة العميل) بالرقم الضريبي أو العنوان المختصر؛ صلاحية إضافة المبيعات.</summary>
    [HttpGet("party-lookup")]
    public async Task<IActionResult> PartyLookup([FromQuery] string? vatNumber, [FromQuery] string? shortAddress, CancellationToken ct)
    {
        await Require(ScreenAction.Create, ct);
        return Success(await _invoices.PartyLookupAsync(vatNumber, shortAddress, ct));
    }

    /// <summary>جهات إرسال PDF الفاتورة للتوصيل (العميل، أمين المستودع، السائق)؛ صلاحية العرض.</summary>
    [HttpGet("{id:guid}/delivery-contacts")]
    public async Task<IActionResult> DeliveryContacts(Guid id, CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        await _permissions.EnsureRecordInScopeAsync("sales-invoice", id, ct);
        return Success(await _invoices.DeliveryContactsAsync(id, ct));
    }

    /// <summary>PDF الفاتورة من بيانات السرفر (للمشاركة مع السائق أو أمين المستودع من الجهاز)؛ صلاحية العرض.</summary>
    [HttpGet("{id:guid}/pdf")]
    public async Task<IActionResult> Pdf(Guid id, [FromServices] IInvoicePdfRenderer renderer, CancellationToken ct)
    {
        await Require(ScreenAction.View, ct);
        await _permissions.EnsureRecordInScopeAsync("sales-invoice", id, ct);
        var doc = await renderer.RenderSalesInvoiceAsync(id, ct);
        return File(doc.Content, doc.ContentType, doc.FileName);
    }
}

[Route("api/v1/purchase-invoices"), ScopedRecord("purchase-invoice")]
[RequireModule(PlatformModules.Accounting)]
public class PurchaseInvoicesController : TradeDocumentsControllerBase
{
    private readonly IPurchaseInvoiceService _purchases;
    private readonly IPermissionService _permissions;

    public PurchaseInvoicesController(IPurchaseInvoiceService service, IPermissionService permissions) : base(service, permissions, "purchases")
    {
        _purchases = service;
        _permissions = permissions;
    }

    [HttpGet("rental-resources")]
    public async Task<IActionResult> RentalResources([FromQuery] Guid supplierId, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync("purchases", ScreenAction.View, ct)) throw new ForbiddenException();
        return Success(await _purchases.RentalResourcesAsync(supplierId, ct));
    }
}

[Route("api/v1/sales-returns"), ScopedRecord("sales-return")]
[RequireModule(PlatformModules.Accounting, PlatformModules.Pos)]
public class SalesReturnsController : TradeReturnsControllerBase
{
    public SalesReturnsController(ISalesReturnService service, IPermissionService permissions) : base(service, permissions, "sales-returns") { }
}

[Route("api/v1/purchase-returns"), ScopedRecord("purchase-return")]
[RequireModule(PlatformModules.Accounting)]
public class PurchaseReturnsController : TradeReturnsControllerBase
{
    public PurchaseReturnsController(IPurchaseReturnService service, IPermissionService permissions) : base(service, permissions, "purchases") { }
}
