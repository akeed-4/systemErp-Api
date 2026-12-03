using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

[Route("api/v1/journalentries"), RequireScreen("accounts", AlsoAllow = "journal-entries"), ScopedRecord("journal-entry")]
public class JournalEntriesController : ErpControllerBase
{
    private readonly IJournalService _journal;
    public JournalEntriesController(IJournalService journal) => _journal = journal;

    [HttpGet] public async Task<IActionResult> List([FromQuery] PaginationParams q, CancellationToken ct) => Success(await _journal.ListAsync(q, ct));
    /// <summary>القائمة بخيارات DevExtreme وتُعيد <c>LoadResult</c> مباشرة دون مغلّف ApiResponse.</summary>
    /// <param name="manual">true: القيود اليدوية وعكسها فقط (شاشة القيود اليومية).</param>
    [HttpGet("load")] public async Task<IActionResult> Load(DataSourceLoadOptions loadOptions, [FromQuery] bool manual, CancellationToken ct)
        => Ok(await _journal.LoadAsync(loadOptions, ct, manual));
    [HttpGet("{id:guid}")] public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Success(await _journal.GetAsync(id, ct));

    // القيود اليدوية تخضع لسياسات الاعتماد: العملية المنطبقة تُحجز ولا تمس الدفاتر إلا عند اعتمادها
    private const string Approval = "journal-entries";

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJournalEntryDto dto, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Create, null, dto, ct) is { } held) return held;
        return Success(await _journal.CreateManualAsync(dto, ct), Messages.JournalEntryPosted);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateJournalEntryDto dto, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Edit, id, dto, ct) is { } held) return held;
        return Success(await _journal.UpdateManualAsync(id, dto, ct), Messages.JournalEntryUpdated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Delete, id, null, ct) is { } held) return held;
        await _journal.DeleteManualAsync(id, ct);
        return Success(Messages.JournalEntryDeleted);
    }

    [HttpPost("{id:guid}/reverse"), RequireScreen("accounts", ScreenAction.Cancel, Legacy = ScreenAction.Create, AlsoAllow = "journal-entries")]
    public async Task<IActionResult> Reverse(Guid id, [FromBody] ReverseJournalEntryDto? dto, CancellationToken ct)
    {
        dto ??= new ReverseJournalEntryDto();
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Reverse, id, dto, ct) is { } held) return held;
        return Success(await _journal.ReverseAsync(id, dto.Reason, ct), Messages.JournalEntryReversed);
    }
}
