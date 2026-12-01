using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

[Route("api/v1/accounts"), RequireScreen("accounts")]
public class AccountsController : CrudController<AccountDto, CreateAccountDto, UpdateAccountDto>
{
    private readonly IAccountService _accounts;
    private readonly IAccountReferenceIntegrityService _integrity;
    private readonly IAccountMoveService _moves;
    public AccountsController(IAccountService accounts, IAccountReferenceIntegrityService integrity, IAccountMoveService moves) : base(accounts)
    {
        _accounts = accounts;
        _integrity = integrity;
        _moves = moves;
    }

    /// <summary>معاينة نقل الحساب إلى أب جديد: الرموز الجديدة له ولأبنائه وما يمنع النقل. لا يغيّر شيئاً.</summary>
    /// النقل بصلاحية مستقلة «account-move» (PermissionService.AccountMoveScreenId) لا بتعديل الحسابات.
    [HttpPost("{id:guid}/move/preview"), RequireScreen("account-move", ScreenAction.Edit)]
    public async Task<IActionResult> PreviewMove(Guid id, [FromBody] AccountMoveRequest request, CancellationToken ct)
        => Success(await _moves.PreviewAsync(id, request, ct));

    /// <summary>ينقل الحساب إلى أب جديد ويعيد ترقيمه هو وأبنائه؛ الأرصدة والقيود والتاريخ كما هي.</summary>
    [HttpPost("{id:guid}/move"), RequireScreen("account-move", ScreenAction.Edit)]
    public async Task<IActionResult> Move(Guid id, [FromBody] AccountMoveRequest request, CancellationToken ct)
        => Success(await _moves.MoveAsync(id, request, ct));

    /// <summary>سجل نقل الحسابات (لحساب أو للكل).</summary>
    [HttpGet("move-history")]
    public async Task<IActionResult> MoveHistory([FromQuery] Guid? accountId, CancellationToken ct) => Success(await _moves.HistoryAsync(accountId, ct));

    /// <summary>آخر نتيجة لفحص سلامة مراجع الحسابات (الرمز ↔ المعرّف).</summary>
    [HttpGet("reference-integrity")]
    public async Task<IActionResult> ReferenceIntegrity(CancellationToken ct) => Success(await _integrity.GetAsync(ct));

    /// <summary>يشغّل فحص السلامة: يربط المراجع بالرمز بحسابات المنشأة ويعيد قائمة ما لم يُحل. لا يغيّر رصيداً ولا ينشئ قيداً.</summary>
    [HttpPost("reference-integrity/run"), RequireScreen("accounts", ScreenAction.Edit)]
    public async Task<IActionResult> RunReferenceIntegrity(CancellationToken ct) => Success(await _integrity.RunAsync(ct));

    /// <summary>فحص حسابات فئات الأصول الثابتة (تحت 121) وحسابي إهلاك كل منها، والحسابات القابلة للربط اليدوي. لا يغيّر شيئاً.</summary>
    [HttpGet("fixed-asset-accounts")]
    public async Task<IActionResult> FixedAssetAccounts(CancellationToken ct) => Success(await _accounts.FixedAssetAccountsReportAsync(ct));

    /// <summary>ينشئ حسابي الإهلاك الناقصين لكل فئة أصل قائمة دون تكرار، ولا يمس الأرصدة أو القيود.</summary>
    [HttpPost("fixed-asset-accounts"), RequireScreen("accounts", ScreenAction.Edit)]
    public async Task<IActionResult> EnsureFixedAssetAccounts(CancellationToken ct) => Success(await _accounts.EnsureFixedAssetAccountsAsync(ct));

    /// <summary>يربط حساباً يدوياً قائماً تحت مجمع الإهلاك و/أو مصروف الإهلاك بفئة أصل (اسمه يتبع الفئة بعدها).</summary>
    [HttpPost("fixed-asset-accounts/link"), RequireScreen("accounts", ScreenAction.Edit)]
    public async Task<IActionResult> LinkFixedAssetAccounts([FromBody] LinkFixedAssetAccountsRequest request, CancellationToken ct)
        => Success(await _accounts.LinkFixedAssetAccountsAsync(request, ct));

    [HttpGet("tree")]
    public async Task<IActionResult> Tree(CancellationToken ct) => Success(await _accounts.GetTreeAsync(ct));

    /// <summary>الرمز المتوقع التالي تحت البنوك (110) أو الصناديق (111)؛ null لغيرهما. يُصرف الفعلي عند الحفظ برمز فارغ.</summary>
    [HttpGet("treasury-next-code/{parentCode}")]
    public async Task<IActionResult> TreasuryNextCode(string parentCode, CancellationToken ct)
        => Success(new { code = await _accounts.PeekTreasuryCodeAsync(parentCode, ct) });

    [HttpGet("ByCode/{code}")]
    public async Task<IActionResult> ByCode(string code, CancellationToken ct) => Success(await _accounts.GetByCodeAsync(code, ct));}
