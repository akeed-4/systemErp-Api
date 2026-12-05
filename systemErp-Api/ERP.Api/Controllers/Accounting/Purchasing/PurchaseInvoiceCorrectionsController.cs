using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>
/// تصحيح فاتورة المشتريات المرحّلة بعد حركات لاحقة على أصنافها: فرق السعر/الخصم/الضريبة، نقل مراكز التكلفة، وزيادة الكمية
/// بفاتورة تكميلية؛ كلٌّ بقيده وتاريخه دون عكس الفاتورة. الترحيل والإلغاء صلاحيتان مستقلتان، وتخضع العمليات لسياسات الاعتماد.
/// </summary>
[Route("api/v1/purchase-invoice-corrections"), RequireScreen(Screen)]
[RequireModule(PlatformModules.Accounting)]
public class PurchaseInvoiceCorrectionsController : ErpControllerBase
{
    private readonly IPurchaseInvoiceCorrectionService _service;
    public PurchaseInvoiceCorrectionsController(IPurchaseInvoiceCorrectionService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] PaginationParams q, [FromQuery] Guid? invoiceId, CancellationToken ct)
        => Success(await _service.ListAsync(q, invoiceId, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Success(await _service.GetAsync(id, ct));

    /// <summary>أثر تعديل الفاتورة: المستهلك والمتاح لكل سطر، والأسعار السارية، والتصحيحات القائمة، والمسارات المسموحة.</summary>
    [HttpGet("impact/{invoiceId:guid}")]
    public async Task<IActionResult> Impact(Guid invoiceId, CancellationToken ct) => Success(await _service.ImpactAsync(invoiceId, ct));

    /// <summary>يحسب فروق التصحيح دون حفظ.</summary>
    [HttpPost("preview"), RequireScreen(Screen, ScreenAction.View)]
    public async Task<IActionResult> Preview([FromBody] SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct)
        => Success(await _service.PreviewAsync(dto, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Screen, ApprovalDocumentCatalog.Create, null, dto, ct) is { } held) return held;
        var created = await _service.CreateAsync(dto, ct);
        return Created($"{Request.Path}/{created.Id}", ApiResponse<PurchaseInvoiceCorrectionDto>.Ok(created, Messages.CreatedSuccessfully).WithStatus(201));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SavePurchaseInvoiceCorrectionDto dto, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Screen, ApprovalDocumentCatalog.Edit, id, dto, ct) is { } held) return held;
        return Success(await _service.UpdateAsync(id, dto, ct), Messages.UpdatedSuccessfully);
    }

    /// <summary>قيد المسودة كما سيُرحَّل الآن (محاكاة لا تحفظ شيئاً).</summary>
    [HttpGet("{id:guid}/journal-preview")]
    public async Task<IActionResult> JournalPreview(Guid id, CancellationToken ct) => Success(await _service.PreviewJournalAsync(id, ct));

    [HttpPost("{id:guid}/post"), RequireScreen(Screen, ScreenAction.Post)]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Screen, ApprovalDocumentCatalog.Post, id, null, ct) is { } held) return held;
        return Success(await _service.PostAsync(id, ct), Messages.PurchaseCorrectionPosted);
    }

    [HttpPost("{id:guid}/cancel"), RequireScreen(Screen, ScreenAction.Cancel)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelPurchaseInvoiceCorrectionDto dto, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Screen, ApprovalDocumentCatalog.Cancel, id, dto, ct) is { } held) return held;
        return Success(await _service.CancelAsync(id, dto, ct), Messages.PurchaseCorrectionCancelled);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Screen, ApprovalDocumentCatalog.Delete, id, null, ct) is { } held) return held;
        await _service.DeleteAsync(id, ct);
        return Success(Messages.DeletedSuccessfully);
    }

    private const string Screen = "purchase-invoice-corrections";
}
