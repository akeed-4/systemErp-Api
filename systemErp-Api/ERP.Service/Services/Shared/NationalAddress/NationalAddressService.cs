using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

/// <summary>
/// تكامل العنوان الوطني للمنشأة الحالية (NationalAddressIntegration): المنشأة من سياق الطلب وحده (لا تُقبل منشأة من الواجهة)، فلا تصل
/// منشأة لإعداد أو استهلاك غيرها. نتائج سبل لا تُحفظ إلا في عنوان العميل نفسه داخل قاعدة المنشأة.
/// </summary>
public class NationalAddressService : INationalAddressService
{
    private readonly ErpDbContext _db;
    private readonly NationalAddressEngine _engine;

    public NationalAddressService(ErpDbContext db, NationalAddressEngine engine) { _db = db; _engine = engine; }

    private Guid TenantId => _db.CurrentTenantId;

    public async Task<NationalAddressTenantStatusDto> StatusAsync(CancellationToken ct = default)
    {
        await using var catalog = _engine.OpenCatalog();
        var state = await _engine.TenantStateAsync(catalog, TenantId, ct);
        return new NationalAddressTenantStatusDto
        {
            Available = state.DisabledReason == null && state.Used < state.Quota,
            Reason = state.DisabledReason,
            Message = state.DisabledReason is { } reason ? NationalAddressEngine.DisabledMessage(reason)
                : state.Used >= state.Quota ? string.Format(Messages.NationalAddressQuotaExceeded, state.Quota) : null,
            Enabled = state.Settings?.Enabled == true,
            Suspended = state.Settings?.Suspended == true,
            MonthlyQuota = state.Quota,
            UsedThisMonth = state.Used,
            NearLimit = state.Quota > 0 && state.Used * 100 >= state.Quota * Math.Clamp(state.Platform.AlertThresholdPercent, 1, 100),
            ShortAddressLookupSupported = false,
        };
    }

    public async Task<NationalAddressTenantStatusDto> SetEnabledAsync(bool enabled, CancellationToken ct = default)
    {
        if (TenantId == Guid.Empty) throw new ForbiddenException();
        await using (var catalog = _engine.OpenCatalog())
        {
            var row = await catalog.Set<NationalAddressTenantSettings>().FirstOrDefaultAsync(s => s.TenantId == TenantId, ct);
            if (row == null) catalog.Add(row = new NationalAddressTenantSettings { TenantId = TenantId });
            row.Enabled = enabled;
            row.UpdatedAt = DateTime.UtcNow;
            await catalog.SaveChangesAsync(ct);
        }
        return await StatusAsync(ct);
    }

    public async Task<NationalAddressResultDto> VerifyAsync(NationalAddressVerifyRequestDto r, CancellationToken ct = default)
    {
        var (b, p, a) = RequireNumbers(r.BuildingNo, r.PostalCode, r.AdditionalNo);
        var result = await _engine.RunAsync($"verify|{b}|{p}|{a}", token => _engine.Provider.VerifyAsync(b, p, a, token), verify: true, ct);
        if (result.Found == true) _engine.Cache.RecordVerified(b, p, a);
        return result;
    }

    public Task<NationalAddressResultDto> SearchAsync(NationalAddressSearchRequestDto r, CancellationToken ct = default)
    {
        var page = Math.Clamp(r.Page, 1, 20);
        var clean = NationalAddressLinks.Clean;
        if (clean(r.Text) is { } text)
        {
            if (text.Length is < 3 or > 200) throw new ValidationFailedException(Messages.NationalAddressSearchInputRequired);
            return _engine.RunAsync($"text|{text.ToLowerInvariant()}|{page}", token => _engine.Provider.FreeTextAsync(text, page, token), verify: false, ct);
        }
        var q = new NationalAddressSearchRequestDto
        {
            City = clean(r.City), District = clean(r.District), Street = clean(r.Street),
            BuildingNo = clean(r.BuildingNo), PostalCode = clean(r.PostalCode), AdditionalNo = clean(r.AdditionalNo), Page = page,
        };
        if (new[] { q.City, q.District, q.Street, q.BuildingNo, q.PostalCode, q.AdditionalNo }.All(v => v == null))
            throw new ValidationFailedException(Messages.NationalAddressSearchInputRequired);
        if (!NationalAddressLinks.IsValidSaudiNumbers(q.BuildingNo, q.PostalCode, q.AdditionalNo))
            throw new ValidationFailedException(Messages.NationalAddressNumbersInvalid);
        var key = string.Join("|", "fixed", q.City, q.District, q.Street, q.BuildingNo, q.PostalCode, q.AdditionalNo, page).ToLowerInvariant();
        return _engine.RunAsync(key, token => _engine.Provider.SearchAsync(q, token), verify: false, ct);
    }

    public Task<NationalAddressResultDto> GeocodeAsync(NationalAddressGeocodeRequestDto r, CancellationToken ct = default)
    {
        decimal? lat = r.Latitude, lng = r.Longitude;
        if (!NationalAddressLinks.TryNormalizeCoordinates(ref lat, ref lng)) throw new ValidationFailedException(Messages.CoordinatesInvalid);
        // تقريب ~11 م للمفتاح: نقاط متقاربة جداً تشترك في النتيجة
        var key = $"geo|{Math.Round(lat!.Value, 4)}|{Math.Round(lng!.Value, 4)}";
        return _engine.RunAsync(key, token => _engine.Provider.GeocodeAsync(lat.Value, lng.Value, token), verify: false, ct);
    }

    public NationalAddressResultDto LookupShortAddress(string? shortAddress)
    {
        var normalized = NationalAddressLinks.NormalizeShortAddress(shortAddress);
        if (normalized == null || !NationalAddressLinks.IsValidShortAddress(normalized)) throw new ValidationFailedException(Messages.ShortAddressInvalid);
        return NationalAddressEngine.Result(NationalAddressStatuses.NotSupported, Messages.NationalAddressShortLookupNotSupported);
    }

    public async Task<NationalAddressLocationVerifyDto> VerifyCustomerLocationAsync(Guid customerId, Guid locationId, CancellationToken ct = default)
    {
        // مرشّح المنشأة على العنوان: عنوان منشأة أخرى «غير موجود»
        var location = await _db.Set<CustomerDeliveryLocation>().FirstOrDefaultAsync(l => l.Id == locationId && l.CustomerId == customerId, ct)
            ?? throw new NotFoundException(Messages.DeliveryLocationNotFound);
        var result = await VerifyAsync(new NationalAddressVerifyRequestDto
        {
            BuildingNo = location.BuildingNo, PostalCode = location.PostalCode, AdditionalNo = location.AdditionalNo,
        }, ct);
        var status = result.Status switch
        {
            NationalAddressStatuses.Ok when result.Found == true => AddressVerificationStatuses.Verified,
            NationalAddressStatuses.Ok or NationalAddressStatuses.NotFound => AddressVerificationStatuses.NotFound,
            NationalAddressStatuses.Unavailable => AddressVerificationStatuses.Failed,
            _ => null, // معطّل أو الحد أو الانشغال: لا محاولة، فلا تتغير حالة العنوان
        };
        if (status != null)
        {
            location.VerificationStatus = status;
            location.VerifiedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
        return new NationalAddressLocationVerifyDto { Result = result, VerificationStatus = location.VerificationStatus, VerifiedAt = location.VerifiedAt };
    }

    private static (string BuildingNo, string PostalCode, string AdditionalNo) RequireNumbers(string? buildingNo, string? postalCode, string? additionalNo)
    {
        var (b, p, a) = (NationalAddressLinks.Clean(buildingNo), NationalAddressLinks.Clean(postalCode), NationalAddressLinks.Clean(additionalNo));
        if (b == null || p == null || a == null || !NationalAddressLinks.IsValidSaudiNumbers(b, p, a))
            throw new ValidationFailedException(Messages.NationalAddressVerifyNeedsNumbers);
        return (b, p, a);
    }
}
