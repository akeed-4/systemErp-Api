using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;
using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

public class CompanyService : ICompanyService
{
    private const string ProtectedPrefix = "enc:";
    private readonly ErpDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ISecretProtector _secrets;
    private readonly ERP.Core.Contracts.Accounting.IZatcaApiClient _zatcaApi;
    private readonly ISessionPolicyService _sessions;
    private readonly IAuditService _audit;

    public CompanyService(ErpDbContext db, ITenantContext tenant, ISecretProtector secrets, ERP.Core.Contracts.Accounting.IZatcaApiClient zatcaApi,
        ISessionPolicyService sessions, IAuditService audit)
    {
        _db = db; _tenant = tenant; _secrets = secrets; _zatcaApi = zatcaApi; _sessions = sessions; _audit = audit;
    }

    // ---------------- سياسة الدخول من جهاز واحد ----------------
    public async Task<SessionPolicyDto> GetSessionPolicyAsync(CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        var (platformDefault, mayOverride) = await SessionPolicyService.PlatformPolicyAsync(_db, ct);
        return new SessionPolicyDto
        {
            SingleSessionEnabled = SessionPolicyService.Effective(t.SingleSessionPerUser, platformDefault, mayOverride),
            TenantChoice = t.SingleSessionPerUser, PlatformDefault = platformDefault, TenantMayOverride = mayOverride,
        };
    }

    public async Task<SessionPolicyDto> SetSessionPolicyAsync(UpdateSessionPolicyDto request, CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        var (_, mayOverride) = await SessionPolicyService.PlatformPolicyAsync(_db, ct);
        if (!mayOverride) throw new ForbiddenException(Messages.SessionPolicyLockedByPlatform);
        var before = t.SingleSessionPerUser;
        t.SingleSessionPerUser = request.SingleSessionEnabled;
        await _db.SaveChangesAsync(ct);
        _sessions.Invalidate(t.Id); // يسري فوراً بلا انتظار انتهاء الذاكرة المؤقتة
        await _audit.LogAsync("SINGLE_SESSION_POLICY_CHANGED", nameof(Tenant), t.Id.ToString(),
            $"{before?.ToString() ?? "default"} → {request.SingleSessionEnabled?.ToString() ?? "default"}", ct);
        return await GetSessionPolicyAsync(ct);
    }

    private async Task<Tenant> LoadAsync(CancellationToken ct)
    {
        var id = _tenant.TenantId ?? throw new UnauthorizedAppException();
        return await _db.Set<Tenant>().FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException(Messages.CompanyNotFound);
    }

    public async Task<TenantDto> GetCurrentAsync(CancellationToken ct = default) => Mapper.Map<TenantDto>(await LoadAsync(ct));

    public async Task<TenantDto> UpdateAsync(UpdateTenantDto r, CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        if (string.IsNullOrWhiteSpace(r.NameAr)) throw new ValidationFailedException(Messages.CompanyArabicNameRequired);
        // فارغ = تبقى المنطقة الحالية (الواجهات القديمة لا ترسلها)
        if (r.TimeZoneId != null && !TenantTimeZone.IsValid(r.TimeZoneId)) throw new ValidationFailedException(Messages.CompanyTimeZoneInvalid);
        if (r.VatNumber != t.VatNumber)
        {
            if (!SaudiVat.IsValid(r.VatNumber))
                throw new ValidationFailedException(Messages.SaudiVatNumberFormat);
            if (await _db.Catalog.Set<Tenant>().IgnoreQueryFilters().AnyAsync(x => x.VatNumber == r.VatNumber && x.Id != t.Id, ct))
                throw new ConflictException(Messages.VatNumberAlreadyRegistered);
        }

        t.NameAr = r.NameAr.Trim(); t.NameEn = r.NameEn; t.VatNumber = r.VatNumber; t.CrNumber = r.CrNumber;
        t.Address = r.Address; t.City = r.City; t.Country = r.Country; t.Phone = r.Phone; t.Email = r.Email;
        t.LogoUrl = r.LogoUrl; t.FinancialYearStart = r.FinancialYearStart; t.FinancialYearEnd = r.FinancialYearEnd;
        if (r.TimeZoneId != null) t.TimeZoneId = r.TimeZoneId.Trim();
        if (r.RequireDeliveryLocationReview is bool review) t.RequireDeliveryLocationReview = review;

        // العنوان الوطني: مصدره بيانات المنشأة، ويُخزَّن في إعدادات الهيئة حيث تقرؤه الفاتورة الإلكترونية والربط
        static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
        static bool Digits(string? v, int n) => v == null || (v.Length == n && v.All(char.IsDigit));
        var z = t.ZatcaConfig;
        var building = r.BuildingNumber == null ? z.BuildingNumber : Clean(r.BuildingNumber);
        var postal = r.PostalCode == null ? z.PostalCode : Clean(r.PostalCode);
        if (r.BuildingNumber != null && !Digits(building, 4)) throw new ValidationFailedException("رقم المبنى في العنوان الوطني 4 أرقام.");
        if (r.PostalCode != null && !Digits(postal, 5)) throw new ValidationFailedException("الرمز البريدي في العنوان الوطني 5 أرقام.");
        if (r.Street != null) z.Street = Clean(r.Street);
        if (r.District != null) z.District = Clean(r.District);
        z.BuildingNumber = building; z.PostalCode = postal;
        // العملة الأساسية والرمز لا يتغيّران بعد التهيئة لأن القيود مسجَّلة بها.
        await _db.SaveChangesAsync(ct);
        return Mapper.Map<TenantDto>(t);
    }

    public async Task<TenantDto> SetZatcaAutoSendAsync(bool enabled, CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        // الحقلان معاً: الأول للعرض القديم، والثاني ما يقرؤه محرك الفواتير حين لا تحدد الشاشة الخيار
        t.ZatcaConfig.AutoSendInvoices = enabled;
        t.ZatcaConfig.AutoSubmitOnInvoiceSave = enabled;
        await _db.SaveChangesAsync(ct);
        return Mapper.Map<TenantDto>(t);
    }

    public async Task<TenantDto> UpdateZatcaConfigAsync(UpdateZatcaConfigDto r, CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        var c = t.ZatcaConfig;
        var environmentChanged = c.Environment != r.Environment;
        if (environmentChanged && await _db.Set<ZatcaUnit>().AnyAsync(u => u.IsActive, ct))
            throw new ConflictException("Disable active ZATCA units before changing the integration environment.");

        c.IsEnabled = r.IsEnabled; c.Environment = r.Environment;
        c.Phase = r.Phase is "phase1" or "phase2" ? r.Phase : c.Phase;

        // null = إبقاء القيمة، والنص الفارغ = مسحها؛ رمز OTP لا يُحفظ مطلقاً.
        c.Csid = environmentChanged ? null : Keep(r.Csid, c.Csid);
        c.BinarySecurityToken = environmentChanged ? null : KeepSecret(r.BinarySecurityToken, c.BinarySecurityToken);
        c.SecretKey = environmentChanged ? null : KeepSecret(r.SecretKey, c.SecretKey);
        c.ApiKey = environmentChanged ? null : KeepSecret(r.ApiKey, c.ApiKey);
        c.ApiSecret = environmentChanged ? null : KeepSecret(r.ApiSecret, c.ApiSecret);
        c.CertificatePem = environmentChanged ? null : KeepSecret(r.CertificatePem, c.CertificatePem);
        c.PrivateKeyPem = environmentChanged ? null : KeepSecret(r.PrivateKeyPem, c.PrivateKeyPem);
        c.Otp = null;

        c.SolutionName = r.SolutionName ?? c.SolutionName; c.SolutionVersion = r.SolutionVersion ?? c.SolutionVersion;
        c.RegisteredDevice = r.RegisteredDevice; c.AutoSendInvoices = r.AutoSendInvoices;
        c.CustomEndpointUrl = environmentChanged ? null : r.CustomEndpointUrl; c.TaxRegistrationNumber = r.TaxRegistrationNumber;
        c.CsrCommonName = r.CsrCommonName; c.OrganizationUnit = r.OrganizationUnit; c.OrganizationName = r.OrganizationName;
        c.CountryCode = r.CountryCode ?? c.CountryCode; c.DeviceSn = r.DeviceSn; c.BusinessCategory = r.BusinessCategory;
        c.AutoSubmitOnInvoiceSave = r.AutoSubmitOnInvoiceSave;
        // العنوان الوطني يُحرَّر من بيانات المنشأة؛ null هنا = يبقى كما هو (شاشة الهيئة لم تعد ترسله)
        c.Street = r.Street ?? c.Street; c.BuildingNumber = r.BuildingNumber ?? c.BuildingNumber;
        c.District = r.District ?? c.District; c.PostalCode = r.PostalCode ?? c.PostalCode;

        await _db.SaveChangesAsync(ct);
        return Mapper.Map<TenantDto>(t);
    }

    private static string? Keep(string? incoming, string? current) => incoming == null ? current : (incoming.Length == 0 ? null : incoming);
    private string? KeepSecret(string? incoming, string? current)
    {
        if (incoming is { Length: 0 }) return null;
        if (!string.IsNullOrWhiteSpace(incoming)) return ProtectedPrefix + _secrets.Protect(incoming.Trim());
        if (string.IsNullOrWhiteSpace(current) || current.StartsWith(ProtectedPrefix, StringComparison.Ordinal)) return current;
        return ProtectedPrefix + _secrets.Protect(current);
    }

    /// <summary>
    /// يفحص الربط فعلاً: الوصول إلى بوابة الهيئة في البيئة المحفوظة (طلب لا يصدر شهادة ولا يستهلك رمز تحقق، برمز HTTP
    /// وزمنه الحقيقيين)، ثم اكتمال البيانات: رقم ضريبي صحيح ومستخدم واحد مربوط على الأقل (يحفظه الربط برمز التحقق
    /// (<see cref="ERP.Core.Contracts.Accounting.IZatcaService.OnboardAsync"/>)). النجاح يشترط الأمرين معاً.
    /// </summary>
    public async Task<ZatcaConnectionTestResultDto> TestZatcaConnectionAsync(CancellationToken ct = default)
    {
        var t = await LoadAsync(ct);
        var c = t.ZatcaConfig;
        var missing = new List<string>();
        if (!SaudiVat.IsValid(t.VatNumber)) missing.Add("VatNumber");
        // الشهادة والمفتاح يُحفظان لكل مستخدم مربوط (ZatcaUnit) لا على المنشأة
        if (!await _db.Set<ZatcaUnit>().AnyAsync(u => u.IsActive, ct)) missing.Add("ZatcaUnit");

        var baseUrl = ERP.Service.Services.Accounting.ZatcaService.BaseUrl(c);
        var probe = await _zatcaApi.ProbeAsync(baseUrl, ct);
        var latency = (int)Math.Min(probe.ElapsedMs, int.MaxValue);
        var ok = probe.Reached && missing.Count == 0;
        c.LastTestDate = DateTime.UtcNow;
        c.LastTestStatus = ok ? ZatcaSubmissionStatus.Cleared : ZatcaSubmissionStatus.Rejected;
        c.LastTestLatencyMs = latency;
        c.LastTestMessage = !probe.Reached
            ? string.Format(Messages.ZatcaTestUnreachable, new Uri(baseUrl).Host, probe.Detail)
            : missing.Count > 0
                ? Messages.ZatcaTestMissingPrefix + string.Join(", ", missing)
                : Messages.ZatcaConnected;
        await _db.SaveChangesAsync(ct);

        return new ZatcaConnectionTestResultDto
        {
            Success = ok, Message = c.LastTestMessage, LatencyMs = latency, Reached = probe.Reached, HttpStatus = probe.HttpStatus,
            MissingFields = missing,
        };
    }
}
