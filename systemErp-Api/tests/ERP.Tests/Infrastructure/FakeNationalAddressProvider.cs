using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;

namespace ERP.Tests.Infrastructure;

/// <summary>
/// بديل سبل في الاختبارات (لا اتصال بالإنترنت): العنوان 1234/12345/5678 موجود، وغيره غير موجود؛ و<see cref="Fail"/> يحاكي انقطاع الخدمة.
/// يعدّ الطلبات الفعلية ليُتحقق أن التخزين المؤقت والحدود والقاطع تمنع الإرسال.
/// </summary>
public sealed class FakeNationalAddressProvider : INationalAddressProvider
{
    public const string Building = "1234", Postal = "12345", Additional = "5678";
    private int _calls;
    public int Calls => _calls;
    public bool Fail { get; set; }
    public bool Configured => true;

    public static NationalAddressDto Known => new()
    {
        BuildingNo = Building, Street = "طريق الملك فهد", District = "العليا", City = "الرياض", Region = "منطقة الرياض",
        PostalCode = Postal, AdditionalNo = Additional, Latitude = 24.7136m, Longitude = 46.6753m,
    };

    public Task<NationalAddressProviderResult> VerifyAsync(string buildingNo, string postalCode, string additionalNo, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _calls);
        if (Fail) return Task.FromResult(new NationalAddressProviderResult { Outcome = NationalAddressProviderOutcome.Failed, Error = "timeout" });
        var found = buildingNo == Building && postalCode == Postal && additionalNo == Additional;
        return Task.FromResult(new NationalAddressProviderResult
        {
            Outcome = found ? NationalAddressProviderOutcome.Ok : NationalAddressProviderOutcome.NotFound, Found = found,
        });
    }

    public Task<NationalAddressProviderResult> SearchAsync(NationalAddressSearchRequestDto request, CancellationToken ct = default)
    {
        Interlocked.Increment(ref _calls);
        if (Fail) return Task.FromResult(new NationalAddressProviderResult { Outcome = NationalAddressProviderOutcome.Failed, Error = "HTTP 500" });
        var match = request.BuildingNo is null or Building && request.PostalCode is null or Postal;
        return Task.FromResult(new NationalAddressProviderResult
        {
            Outcome = match ? NationalAddressProviderOutcome.Ok : NationalAddressProviderOutcome.NotFound,
            Addresses = match ? new List<NationalAddressDto> { Known } : new(),
        });
    }

    public Task<NationalAddressProviderResult> FreeTextAsync(string text, int page, CancellationToken ct = default)
        => SearchAsync(new NationalAddressSearchRequestDto(), ct);

    public Task<NationalAddressProviderResult> GeocodeAsync(decimal latitude, decimal longitude, CancellationToken ct = default)
        => SearchAsync(new NationalAddressSearchRequestDto(), ct);
}
