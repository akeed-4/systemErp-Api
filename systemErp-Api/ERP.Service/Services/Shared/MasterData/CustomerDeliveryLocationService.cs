using ERP.Core.Contracts.Shared;
using ERP.Service.Data;

namespace ERP.Service.Services.Shared;

/// <summary>
/// عناوين العميل (عناوين التوصيل بحقول العنوان الوطني): عنوان افتراضي فعال واحد (تعيين غيره يلغي السابق)، والمستخدم في فاتورة بيع
/// أو بيان تسليم يُعطَّل بدل حذفه. حالة التحقق يحسبها الخادم: تعديل حقول العنوان الوطني يعيدها «غير محقق».
/// التعديلات تُسجَّل تلقائياً في سجل التدقيق (<c>AuditTrailInterceptor</c>).
/// </summary>
public class CustomerDeliveryLocationService : ICustomerDeliveryLocationService
{
    private readonly ErpDbContext _db;
    private readonly ITransactionRunner _tx;
    private readonly NationalAddressCache _evidence;
    public CustomerDeliveryLocationService(ErpDbContext db, ITransactionRunner tx, NationalAddressCache evidence) { _db = db; _tx = tx; _evidence = evidence; }

    public async Task<List<CustomerDeliveryLocationDto>> ListAsync(Guid customerId, bool includeInactive, CancellationToken ct = default)
    {
        var items = await _db.Set<CustomerDeliveryLocation>().AsNoTracking()
            .Where(l => l.CustomerId == customerId && (includeInactive || l.IsActive))
            .OrderByDescending(l => l.IsDefault).ThenBy(l => l.Name).ToListAsync(ct);
        var ids = items.Select(l => (Guid?)l.Id).ToList();
        var used = await _db.Set<DeliveryNote>().AsNoTracking().Where(n => ids.Contains(n.DeliveryLocationId))
            .Select(n => n.DeliveryLocationId!.Value).Distinct().ToListAsync(ct);
        used.AddRange(await _db.Set<SalesInvoice>().AsNoTracking().Where(i => ids.Contains(i.DeliveryLocationId))
            .Select(i => i.DeliveryLocationId!.Value).Distinct().ToListAsync(ct));
        return items.Select(l => ToDto(l, used.Contains(l.Id))).ToList();
    }

    public Task<CustomerDeliveryLocationDto> CreateAsync(Guid customerId, SaveCustomerDeliveryLocationDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            if (!await _db.Set<Customer>().AnyAsync(c => c.Id == customerId, token)) throw new NotFoundException(Messages.CustomerNotFound);
            var location = new CustomerDeliveryLocation { CustomerId = customerId };
            await ApplyAsync(location, r, token);
            _db.Add(location);
            await _db.SaveChangesAsync(token);
            return ToDto(location, false);
        }, ct);

    public Task<CustomerDeliveryLocationDto> UpdateAsync(Guid customerId, Guid id, SaveCustomerDeliveryLocationDto r, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var location = await LoadAsync(customerId, id, token);
            await ApplyAsync(location, r, token);
            await _db.SaveChangesAsync(token);
            return ToDto(location, await IsUsedAsync(id, token));
        }, ct);

    public Task<bool> DeleteAsync(Guid customerId, Guid id, CancellationToken ct = default)
        => _tx.RunAsync(async token =>
        {
            var location = await LoadAsync(customerId, id, token);
            var used = await IsUsedAsync(id, token);
            if (used) { location.IsActive = false; location.IsDefault = false; }
            else _db.Remove(location);
            await _db.SaveChangesAsync(token);
            return !used;
        }, ct);

    private async Task<CustomerDeliveryLocation> LoadAsync(Guid customerId, Guid id, CancellationToken ct)
        => await _db.Set<CustomerDeliveryLocation>().FirstOrDefaultAsync(l => l.Id == id && l.CustomerId == customerId, ct)
            ?? throw new NotFoundException(Messages.DeliveryLocationNotFound);

    private async Task<bool> IsUsedAsync(Guid id, CancellationToken ct)
        => await _db.Set<DeliveryNote>().AnyAsync(n => n.DeliveryLocationId == id, ct)
            || await _db.Set<SalesInvoice>().AnyAsync(i => i.DeliveryLocationId == id, ct);

    private async Task ApplyAsync(CustomerDeliveryLocation l, SaveCustomerDeliveryLocationDto r, CancellationToken ct)
    {
        var clean = NationalAddressLinks.Clean;
        var shortAddress = NationalAddressLinks.NormalizeShortAddress(r.ShortAddress);
        if (!NationalAddressLinks.IsValidShortAddress(shortAddress)) throw new ValidationFailedException(Messages.ShortAddressInvalid);
        var country = string.IsNullOrWhiteSpace(r.Country) ? "SA" : r.Country.Trim().ToUpperInvariant();
        var (buildingNo, street, district, city) = (clean(r.BuildingNo), clean(r.Street), clean(r.District), clean(r.City));
        var (postalCode, additionalNo) = (clean(r.PostalCode), clean(r.AdditionalNo));
        if (country == "SA" && !NationalAddressLinks.IsValidSaudiNumbers(buildingNo, postalCode, additionalNo))
            throw new ValidationFailedException(Messages.NationalAddressNumbersInvalid);
        var url = NationalAddressLinks.NormalizeUrl(r.LocationUrl);
        if (!NationalAddressLinks.IsValidUrl(url)) throw new ValidationFailedException(Messages.LocationUrlInvalid);
        var (lat, lng) = (r.Latitude, r.Longitude);
        if (lat == null && lng == null && NationalAddressLinks.TryParseCoordinates(url) is { } point) (lat, lng) = (point.Latitude, point.Longitude);
        if (!NationalAddressLinks.TryNormalizeCoordinates(ref lat, ref lng)) throw new ValidationFailedException(Messages.CoordinatesInvalid);
        var address = clean(r.Address) ?? NationalAddressLinks.Compose(shortAddress, buildingNo, street, district, city, postalCode, additionalNo);
        if (string.IsNullOrWhiteSpace(r.Name) || address == null) throw new ValidationFailedException(Messages.DeliveryLocationNameAddressRequired);

        if (r.IsDefault && r.IsActive)
        {
            // الافتراضي السابق يُلغى ويُحفظ قبل تعديل هذا العنوان (فهرس فريد على الافتراضي الفعال)
            var others = await _db.Set<CustomerDeliveryLocation>()
                .Where(x => x.CustomerId == l.CustomerId && x.Id != l.Id && x.IsDefault).ToListAsync(ct);
            if (others.Count > 0)
            {
                foreach (var o in others) o.IsDefault = false;
                await _db.SaveChangesAsync(ct);
            }
        }

        // تعديل أي حقل من العنوان الوطني يُسقط التحقق السابق (ومصدر «سبل» معه)
        var nationalChanged = l.ShortAddress != shortAddress || l.Country != country || l.BuildingNo != buildingNo || l.Street != street
            || l.District != district || l.City != city || l.PostalCode != postalCode || l.AdditionalNo != additionalNo;
        if (nationalChanged)
        {
            l.VerificationStatus = AddressVerificationStatuses.Unverified;
            l.VerifiedAt = null;
            if (l.Source == AddressSources.Spl) l.Source = AddressSources.Manual;
        }
        var source = clean(r.Source)?.ToLowerInvariant();
        if (source != null && AddressSources.ClientSettable.Contains(source) && (nationalChanged || l.Source != AddressSources.Spl)) l.Source = source;
        // أكّد سبل هذه الأرقام مؤخراً (تحقق أو بحث عبر الخادم): يُحفظ محققاً بلا طلب جديد، ومصدره «سبل» إن طابقت بقية حقوله ما أعاده
        if (nationalChanged && country == "SA" && _evidence.IsVerified(buildingNo, postalCode, additionalNo))
        {
            l.VerificationStatus = AddressVerificationStatuses.Verified;
            l.VerifiedAt = DateTime.UtcNow;
            if (_evidence.Find(buildingNo, postalCode, additionalNo) is { } spl
                && Same(spl.Street, street) && Same(spl.District, district) && Same(spl.City, city))
                l.Source = AddressSources.Spl;
        }

        l.Name = r.Name.Trim(); l.Address = address;
        l.ShortAddress = shortAddress; l.Country = country;
        l.BuildingNo = buildingNo; l.Street = street; l.District = district; l.City = city;
        l.PostalCode = postalCode; l.AdditionalNo = additionalNo;
        l.LocationUrl = url; l.Latitude = lat; l.Longitude = lng;
        l.ContactName = clean(r.ContactName); l.ContactPhone = clean(r.ContactPhone); l.Notes = clean(r.Notes);
        l.IsActive = r.IsActive;
        l.IsDefault = r.IsDefault && r.IsActive;
    }

    private static bool Same(string? a, string? b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static CustomerDeliveryLocationDto ToDto(CustomerDeliveryLocation l, bool used) => new()
    {
        Id = l.Id, CustomerId = l.CustomerId, Name = l.Name, Address = l.Address,
        ShortAddress = l.ShortAddress, Country = l.Country, Street = l.Street, BuildingNo = l.BuildingNo,
        PostalCode = l.PostalCode, AdditionalNo = l.AdditionalNo, LocationUrl = l.LocationUrl,
        VerificationStatus = l.VerificationStatus, VerifiedAt = l.VerifiedAt, Source = l.Source,
        City = l.City, District = l.District,
        Latitude = l.Latitude, Longitude = l.Longitude, ContactName = l.ContactName, ContactPhone = l.ContactPhone, Notes = l.Notes,
        IsDefault = l.IsDefault, IsActive = l.IsActive, IsUsed = used,
    };
}
