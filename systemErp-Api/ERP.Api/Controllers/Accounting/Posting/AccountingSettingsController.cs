using ERP.Api.Infrastructure;
using ERP.Core.Contracts.Accounting;
using ERP.Core.DTOs.Accounting;
using Microsoft.AspNetCore.Mvc;

namespace ERP.Api.Controllers.Accounting;

/// <summary>إعدادات الحسابات المحاسبية وطريقة الجرد (شاشة موحدة).</summary>
[Route("api/v1/accounting-settings"), RequireScreen("accounting-settings")]
public class AccountingSettingsController : ErpControllerBase
{
    private readonly IAccountingSettingsService _settings;
    public AccountingSettingsController(IAccountingSettingsService settings) => _settings = settings;

    [HttpGet] public async Task<IActionResult> Get(CancellationToken ct) => Success(await _settings.GetAsync(ct));

    [HttpGet("vat-rates")]
    public async Task<IActionResult> VatRates(CancellationToken ct) => Success(await _settings.GetVatRatesAsync(ct));

    [HttpPost("vat-rates"), RequireScreen("accounting-settings", ScreenAction.Edit)]
    public async Task<IActionResult> AddVatRate([FromBody] SaveVatRateConfigurationDto request, CancellationToken ct)
        => Success(await _settings.AddVatRateAsync(request, ct), Messages.AccountingSettingsSaved);

    /// <summary>خيارات التسعير لكل مستخدم (بلا صلاحية الشاشة): هل الشامل للضريبة مفعّل للمبيعات، وهل سعر بطاقة الصنف شامل الضريبة.</summary>
    [HttpGet("pricing-options"), AuthenticatedOnly]
    public async Task<IActionResult> PricingOptions(CancellationToken ct)
        => Success(new
        {
            allowSalesVatInclusivePricing = await _settings.SalesVatInclusiveAllowedAsync(ct),
            itemPricesIncludeVat = await _settings.ItemPricesIncludeVatAsync(ct),
        });

    /// <summary>خيارات الطباعة لكل مستخدم (بلا صلاحية الشاشة): مقاس الطباعة الافتراضي للمنشأة (a4 / thermal / thermal58).</summary>
    [HttpGet("print-options"), AuthenticatedOnly]
    public async Task<IActionResult> PrintOptions(CancellationToken ct)
        => Success(new { defaultPrintFormat = await _settings.DefaultPrintFormatAsync(ct) });

    /// <summary>سياسة تسليم المبيعات واستلام المشتريات لكل مستخدم (بلا صلاحية الشاشة): تُظهر/تُخفي حالة التسليم والبيانات من الفاتورة ومتابعتها.</summary>
    [HttpGet("delivery-options"), AuthenticatedOnly]
    public async Task<IActionResult> DeliveryOptions(CancellationToken ct) => Success(await _settings.DeliveryPolicyAsync(ct));

    [HttpPut]
    public async Task<IActionResult> Save([FromBody] SaveAccountingSettingsDto dto, CancellationToken ct)
        => Success(await _settings.SaveAsync(dto, ct), Messages.AccountingSettingsSaved);

    /// <summary>تهيئة حسابات العقود الناقصة وربطها (لا يغيّر الإعدادات المحددة)؛ يعيد تقرير ما أُنشئ وأُعيد استخدامه وما يحتاج تدخلاً.</summary>
    [HttpPost("contract-accounts")]
    public async Task<IActionResult> InitializeContractAccounts(CancellationToken ct)
        => Success(await _settings.InitializeContractAccountsAsync(ct));

    /// <summary>فحص اكتمال حسابات الجرد الدوري (معاينة بلا كتابة: ما سيُنشأ «ناقص»).</summary>
    [HttpGet("periodic-accounts")]
    public async Task<IActionResult> PeriodicAccountsStatus(CancellationToken ct)
        => Success(await _settings.GetPeriodicAccountsStatusAsync(ct));

    /// <summary>تهيئة حسابات الجرد الدوري الناقصة وربطها (لا يغيّر الإعدادات المحددة)؛ يعيد تقرير النتيجة.</summary>
    [HttpPost("periodic-accounts"), RequireScreen("accounting-settings", ScreenAction.Edit)]
    public async Task<IActionResult> InitializePeriodicAccounts(CancellationToken ct)
        => Success(await _settings.InitializePeriodicAccountsAsync(ct));

    /// <summary>فحص اكتمال حسابات إضافة الورش أو التأجير (`workshop` / `equipment_rental`؛ للمنشأة المرخّصة بها).</summary>
    [HttpGet("module-accounts/{module}")]
    public async Task<IActionResult> ModuleAccountsStatus(string module, CancellationToken ct)
        => Success(await _settings.GetModuleAccountsStatusAsync(module, ct));

    /// <summary>تهيئة حسابات الإضافة الناقصة وربطها (لا يغيّر الإعدادات المحددة)؛ يعيد تقرير النتيجة.</summary>
    [HttpPost("module-accounts/{module}"), RequireScreen("accounting-settings", ScreenAction.Edit)]
    public async Task<IActionResult> InitializeModuleAccounts(string module, CancellationToken ct)
        => Success(await _settings.InitializeModuleAccountsAsync(module, ct));

    /// <summary>معاينة معالجة قيود الجرد الدوري القديمة التي نقلت رصيد المخزون إلى بضاعة أول المدة.</summary>
    [HttpGet("periodic-legacy")]
    public async Task<IActionResult> PeriodicLegacy(CancellationToken ct)
        => Success(await _settings.GetPeriodicLegacyAsync(ct));

    /// <summary>تنفيذ المعالجة للمنشأة الحالية (يتطلب أيضاً صلاحية ترحيل القيود؛ تُفحص في الخدمة).</summary>
    [HttpPost("periodic-legacy"), RequireScreen("accounting-settings", ScreenAction.Edit)]
    public async Task<IActionResult> ApplyPeriodicLegacy([FromBody] ApplyPeriodicLegacyDto dto, CancellationToken ct)
        => Success(await _settings.ApplyPeriodicLegacyAsync(dto, ct));
}
