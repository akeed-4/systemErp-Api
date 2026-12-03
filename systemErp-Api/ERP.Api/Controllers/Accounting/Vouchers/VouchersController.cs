using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>
/// سندات القبض والصرف العادية والمركّبة: نقطة API واحدة وخدمة واحدة، وصلاحية مستقلة لكل نوع (شاشته في الواجهة).
/// الدخول بصلاحية الشاشة القديمة «vouchers» أو أي شاشة نوع؛ والإنشاء والتعديل والحذف بصلاحية شاشة نوع السند نفسه
/// (ترث «vouchers» حتى تُحفظ لها صلاحية مستقلة، فلا يتغير شيء على المستخدمين الحاليين).
/// </summary>
[Route("api/v1/vouchers"), RequireScreen("vouchers", AlsoAllow = VoucherScreens.All), ScopedRecord("voucher")]
public class VouchersController : ErpControllerBase
{
    private readonly IVoucherService _vouchers;
    private readonly IPartyAgingService _aging;
    private readonly IPermissionService _permissions;
    public VouchersController(IVoucherService vouchers, IPartyAgingService aging, IPermissionService permissions)
    {
        _vouchers = vouchers; _aging = aging; _permissions = permissions;
    }

    /// <summary>الفواتير الآجلة المفتوحة لحساب عميل/مورد: يُوزَّع عليها السند عند السداد.</summary>
    [HttpGet("OpenInvoices")]
    public async Task<IActionResult> OpenInvoices([FromQuery] string partyAccountCode, CancellationToken ct)
        => Success(await _aging.OpenInvoicesAsync(partyAccountCode, ct));

    [HttpGet] public async Task<IActionResult> List([FromQuery] PaginationParams q, CancellationToken ct) => Success(await _vouchers.ListAsync(q, ct));
    [HttpGet("{id:guid}")] public async Task<IActionResult> Get(Guid id, CancellationToken ct) => Success(await _vouchers.GetAsync(id, ct));

    // سندات القبض والصرف تخضع لسياسات الاعتماد: العملية المنطبقة تُحجز ولا يُرحَّل قيدها إلا عند اعتمادها
    private const string Approval = "vouchers";

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateVoucherDto dto, CancellationToken ct)
    {
        await RequireTypeAsync(dto.Type, dto.IsCompound, ScreenAction.Create, ct);
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Create, null, dto, ct) is { } held) return held;
        return Success(await _vouchers.CreateAsync(dto, ct), Messages.VoucherCreatedAndPosted);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateVoucherDto dto, CancellationToken ct)
    {
        // النوع والتركيب من السند المحفوظ (لا يتغيران بالتعديل؛ الخدمة ترفض تغييرهما)
        var current = await _vouchers.GetAsync(id, ct);
        await RequireTypeAsync(current.Type, current.IsCompound, ScreenAction.Edit, ct);
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Edit, id, dto, ct) is { } held) return held;
        return Success(await _vouchers.UpdateAsync(id, dto, ct), Messages.VoucherUpdatedAndReposted);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var current = await _vouchers.GetAsync(id, ct);
        await RequireTypeAsync(current.Type, current.IsCompound, ScreenAction.Delete, ct);
        if (await HoldForApprovalAsync(Approval, ApprovalDocumentCatalog.Delete, id, null, ct) is { } held) return held;
        await _vouchers.DeleteAsync(id, ct);
        return Success(Messages.VoucherDeletedAndReversed);
    }

    private async Task RequireTypeAsync(VoucherType type, bool compound, ScreenAction action, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync(VoucherScreens.For(type, compound), action, ct)) throw new ForbiddenException();
    }
}

/// <summary>شاشات صلاحيات السندات بالنوع (معرّفاتها في PermissionCatalog ومسارات الواجهة).</summary>
public static class VoucherScreens
{
    public const string Receipt = "receipt-vouchers";
    public const string Payment = "payment-vouchers";
    public const string CompoundReceipt = "compound-receipt-vouchers";
    public const string CompoundPayment = "compound-payment-vouchers";
    public const string All = Receipt + "," + Payment + "," + CompoundReceipt + "," + CompoundPayment;

    public static string For(VoucherType type, bool compound) => (type, compound) switch
    {
        (VoucherType.Receipt, false) => Receipt,
        (VoucherType.Receipt, true) => CompoundReceipt,
        (_, false) => Payment,
        _ => CompoundPayment,
    };
}
