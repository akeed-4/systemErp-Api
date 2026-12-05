using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using ERP.Core.DTOs.Accounting.Sales;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>
/// التقارير القائمية تقبل خيارات DevExtreme (filter/sort/group/skip/take/totalSummary/groupSummary/requireTotalCount)
/// وتُعيد <c>LoadResult</c> مباشرة ({ data, totalCount, summary, groupCount }) كما يتوقعها CustomStore، دون مغلّف ApiResponse.
/// التقارير المفردة (KPIs) تبقى بمغلّف ApiResponse.
/// </summary>
[Route("api/v1/reports")]
public class ReportsController : ErpControllerBase
{
    private readonly IAccountingReportService _accounting;
    private readonly IInventoryReportService _inventory;
    private readonly IPartyAgingService _aging;
    private readonly IAccountingIntegrityService _integrity;
    private readonly IDashboardService _dashboard;
    private readonly IZatcaSubmissionScheduler _zatcaSubmissions;
    private readonly ERP.Core.Contracts.Shared.IPermissionService _permissions;

    public ReportsController(IAccountingReportService accounting, IInventoryReportService inventory, IPartyAgingService aging, IAccountingIntegrityService integrity,
        IDashboardService dashboard, IZatcaSubmissionScheduler zatcaSubmissions, ERP.Core.Contracts.Shared.IPermissionService permissions)
    {
        _aging = aging; _integrity = integrity; _dashboard = dashboard;
        _accounting = accounting; _inventory = inventory;
        _zatcaSubmissions = zatcaSubmissions; _permissions = permissions;
    }

    /// <summary>تقرير صلاحية التشغيلات: الأرصدة القائمة بحالتها (منتهية / قريبة الانتهاء / صالحة) لموقع أو للكل.</summary>
    [HttpGet("BatchExpiry"), RequireScreen("reports")]
    public async Task<IActionResult> BatchExpiry([FromServices] ERP.Core.Contracts.Shared.IInventoryService inventory, [FromQuery] Guid? warehouseId,
        [FromQuery] string? status, [FromQuery] int? withinDays, CancellationToken ct)
        => Success(await inventory.GetExpiryReportAsync(warehouseId, status, withinDays, ct));

    // ---------- تقارير مفردة (KPIs) ----------
    /// <summary>مؤشرات لوحة القيادة (FinancialStats).</summary>
    [HttpGet("FinancialStats"), RequireScreen("dashboard")]
    public async Task<IActionResult> Stats(CancellationToken ct) => Success(await _accounting.GetFinancialStatsAsync(ct));

    /// <summary>أعداد وإجماليات لوحة التحكم (showroom=true يضيف مؤشرات المعارض).</summary>
    [HttpGet("DashboardSummary"), RequireScreen("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] bool showroom, CancellationToken ct) => Success(await _dashboard.GetSummaryAsync(showroom, ct));

    [HttpGet("FinancialSummary"), RequireScreen("reports")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Success(await _accounting.GetFinancialSummaryAsync(ct));

    [HttpGet("BalanceSheet"), RequireScreen("reports")]
    public async Task<IActionResult> BalanceSheet([FromQuery] DateTime? asOf, [FromQuery] string? module, CancellationToken ct) => Success(await _accounting.GetBalanceSheetAsync(asOf, module, ct));

    [HttpGet("VatReturn"), RequireScreen("reports")]
    public async Task<IActionResult> Vat([FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] string? module, CancellationToken ct)
        => Success(await _accounting.GetVatReturnAsync(from, to, module, ct));

    [HttpGet("VatDetails"), RequireScreen("reports")]
    public async Task<IActionResult> VatDetails([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _accounting.LoadVatDetailsAsync(q, loadOptions, ct));

    [HttpGet("ZatcaInvoices"), RequireScreen("reports")]
    public async Task<IActionResult> ZatcaInvoices([FromQuery] string? submissionStatus, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _zatcaSubmissions.LoadInvoicesAsync(submissionStatus, loadOptions, ct));

    [HttpPost("ZatcaInvoices/SendSelected"), RequireScreen("reports")]
    public async Task<IActionResult> SendSelectedZatcaInvoices([FromBody] ZatcaBatchSendRequestDto request, CancellationToken ct)
    {
        if (!await _permissions.HasPermissionAsync("zatca", ScreenAction.Edit, ct)) throw new ForbiddenException();
        return Success(await _zatcaSubmissions.SendNowAsync(request.InvoiceIds, ct));
    }

    // ---------- سلامة الدفاتر ----------
    /// <summary>الحسابات التي يختلف رصيدها المخزَّن عن مجموع حركاتها في القيود.</summary>
    [HttpGet("BalanceIntegrity"), RequireScreen("reports")]
    public async Task<IActionResult> BalanceIntegrity(CancellationToken ct) => Success(await _integrity.CheckBalancesAsync(ct));

    /// <summary>يعيد رصيد كل حساب مختلف إلى مجموع حركاته (يتطلب صلاحية تعديل الحسابات).</summary>
    [HttpPost("BalanceIntegrity/rebuild"), RequireScreen("accounts", ScreenAction.Edit)]
    public async Task<IActionResult> RebuildBalances(CancellationToken ct) => Success(await _integrity.RebuildBalancesAsync(ct));

    /// <summary>قيمة المخزون من سجله التفصيلي مقابل أرصدة حسابات المخزون.</summary>
    [HttpGet("InventoryReconciliation"), RequireScreen("reports")]
    public async Task<IActionResult> InventoryReconciliation(CancellationToken ct) => Success(await _integrity.GetInventoryReconciliationAsync(ct));

    /// <summary>أعمار الديون (type = receivable للعملاء أو payable للموردين) حتى تاريخ.</summary>
    [HttpGet("Aging"), RequireScreen("reports")]
    public async Task<IActionResult> Aging([FromQuery] string type = "receivable", [FromQuery] DateTime? asOf = null, CancellationToken ct = default)
        => Success(await _aging.GetAsync(receivable: !string.Equals(type, "payable", StringComparison.OrdinalIgnoreCase), asOf, ct));

    /// <summary>رأس كشف الحساب (الرصيد الافتتاحي والختامي) مع الحركات كاملة؛ entries=false يعيد الرأس وحده (الحركات من /Entries).</summary>
    [HttpGet("AccountStatement/{code}"), RequireScreen("reports")]
    public async Task<IActionResult> Statement(string code, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? module, [FromQuery] Guid? costCenterId,
        [FromQuery] bool entries = true, [FromQuery] Guid? warehouseId = null, CancellationToken ct = default)
        => Success(await _accounting.GetAccountStatementAsync(code, from, to, module, costCenterId, entries, warehouseId, ct));

    // ---------- تقارير قائمية (DevExtreme loadOptions) ----------
    [HttpGet("TrialBalance"), RequireScreen("reports")]
    public async Task<IActionResult> TrialBalance([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? module, DataSourceLoadOptions loadOptions, [FromQuery] Guid? warehouseId, CancellationToken ct)
        => Ok(await _accounting.LoadTrialBalanceAsync(from, to, loadOptions, module, warehouseId, ct));

    [HttpGet("AccountStatement/{code}/Entries"), RequireScreen("reports")]
    public async Task<IActionResult> StatementEntries(string code, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? module, [FromQuery] Guid? costCenterId, DataSourceLoadOptions loadOptions, [FromQuery] Guid? warehouseId, CancellationToken ct)
        => Ok(await _accounting.LoadAccountStatementEntriesAsync(code, from, to, loadOptions, module, costCenterId, warehouseId, ct));

    /// <summary>الأرصدة الحالية للحسابات بعمودي مدين/دائن (ميزان الأرصدة في شاشة التقارير).</summary>
    [HttpGet("AccountBalances"), RequireScreen("reports")]
    public async Task<IActionResult> AccountBalances([FromQuery] string? module, DataSourceLoadOptions loadOptions, [FromQuery] Guid? warehouseId, CancellationToken ct)
        => Ok(await _accounting.LoadAccountBalancesAsync(loadOptions, module, warehouseId, ct));

    /// <summary>دفتر اليومية: سطر لكل طرف مدين/دائن.</summary>
    [HttpGet("JournalLedger"), RequireScreen("reports")]
    public async Task<IActionResult> JournalLedger([FromQuery] string? module, [FromQuery] Guid? costCenterId, [FromQuery] string? source, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _accounting.LoadJournalLedgerAsync(loadOptions, module, costCenterId, source, ct));

    /// <summary>توزيع مدفوعات المبيعات (dateFrom/dateTo + خيارات DevExtreme).</summary>
    [HttpGet("SalesPaymentBreakdown"), RequireScreen("reports")]
    public async Task<IActionResult> SalesPaymentBreakdown([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _accounting.LoadSalesPaymentBreakdownAsync(q, loadOptions, ct));

    [HttpGet("InventoryAudit"), RequireScreen("reports")]
    public async Task<IActionResult> Audit([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadInventoryAuditAsync(q, loadOptions, ct));

    [HttpGet("ItemMovements"), RequireScreen("reports")]
    public async Task<IActionResult> Movements([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadItemMovementsAsync(q, loadOptions, ct));

    [HttpGet("ItemLedger"), RequireScreen("reports")]
    public async Task<IActionResult> Ledger([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadItemLedgerAsync(q, loadOptions, ct));

    /// <summary>الحركة التجارية لكل صنف: docType=sales (افتراضي) أو purchase، بمرتجعاتها.</summary>
    [HttpGet("ItemTrade"), RequireScreen("reports")]
    public async Task<IActionResult> ItemTrade([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadItemTradeAsync(q, loadOptions, ct));

    [HttpGet("TradeCommercial"), RequireScreen("reports")]
    public async Task<IActionResult> Trade([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadCommercialTradeAsync(q, loadOptions, ct));

    [HttpGet("BusinessActivity"), RequireScreen("reports")]
    public async Task<IActionResult> BusinessActivity([FromQuery] ReportQueryDto q, DataSourceLoadOptions loadOptions, CancellationToken ct)
        => Ok(await _inventory.LoadBusinessActivityAsync(q, loadOptions, ct));
}
