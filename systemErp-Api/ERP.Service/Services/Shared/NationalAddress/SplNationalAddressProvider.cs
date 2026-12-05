using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ERP.Service.Services.Shared;

/// <summary>
/// مزوّد سبل للعنوان الوطني بالعمليات المنشورة في بوابة المطورين (api.address.gov.sa) وحدها:
/// <list type="bullet">
/// <item>التحقق: <c>v3.1/address/address-verify</c> (Buildingnumber, Zipcode, Additionalnumber) ← <c>addressfound</c>.</item>
/// <item>البحث بالحقول: <c>v3.1/address/address-fixed-params</c> (cityname, districtname, streetname, Buildingnumber, Zipcode, Additionalnumber, page).</item>
/// <item>البحث بالنص: <c>v3.1/address/address-free-text</c> (addressstring, page).</item>
/// <item>العنوان من الإحداثيات: <c>v3.1/address/address-geocode</c> (lat, long).</item>
/// </list>
/// المشترك: <c>api_key</c> و<c>format=JSON</c> و<c>language</c> و<c>encode=utf8</c> (الترميز الافتراضي windows-1256). أسماء المعاملات كما في أمثلة
/// الصفحات الموثقة؛ تُراجَع مع أول اختبار بمفتاح حقيقي. البحث بالعنوان المختصر غير منشور فلا يُنفَّذ.
/// المفتاح في الرابط بحسب التوثيق، فلا يُسجَّل الرابط أبداً (عميل HTTP بلا سجلات، والأخطاء بلا رابط).
/// </summary>
public sealed class SplNationalAddressProvider : INationalAddressProvider
{
    public const string HttpClientName = "spl-national-address";
    private const string VerifyPath = "v3.1/address/address-verify";
    private const string FixedPath = "v3.1/address/address-fixed-params";
    private const string FreeTextPath = "v3.1/address/address-free-text";
    private const string GeocodePath = "v3.1/address/address-geocode";

    private readonly IHttpClientFactory _http;
    private readonly NationalAddressOptions _options;
    private readonly ILogger<SplNationalAddressProvider> _log;

    public SplNationalAddressProvider(IHttpClientFactory http, IOptions<NationalAddressOptions> options, ILogger<SplNationalAddressProvider> log)
    {
        _http = http; _options = options.Value; _log = log;
    }

    public bool Configured => _options.Configured;

    public Task<NationalAddressProviderResult> VerifyAsync(string buildingNo, string postalCode, string additionalNo, CancellationToken ct = default)
        => SendAsync("verify", VerifyPath, new()
        {
            ["Buildingnumber"] = buildingNo, ["Zipcode"] = postalCode, ["Additionalnumber"] = additionalNo,
        }, verify: true, ct);

    public Task<NationalAddressProviderResult> SearchAsync(NationalAddressSearchRequestDto r, CancellationToken ct = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["cityname"] = r.City, ["districtname"] = r.District, ["streetname"] = r.Street,
            ["Buildingnumber"] = r.BuildingNo, ["Zipcode"] = r.PostalCode, ["Additionalnumber"] = r.AdditionalNo,
            ["page"] = r.Page.ToString(CultureInfo.InvariantCulture),
        };
        return SendAsync("fixed-search", FixedPath, query, verify: false, ct);
    }

    public Task<NationalAddressProviderResult> FreeTextAsync(string text, int page, CancellationToken ct = default)
        => SendAsync("free-text", FreeTextPath, new()
        {
            ["addressstring"] = text, ["page"] = page.ToString(CultureInfo.InvariantCulture),
        }, verify: false, ct);

    public Task<NationalAddressProviderResult> GeocodeAsync(decimal latitude, decimal longitude, CancellationToken ct = default)
        => SendAsync("geocode", GeocodePath, new()
        {
            ["lat"] = latitude.ToString(CultureInfo.InvariantCulture), ["long"] = longitude.ToString(CultureInfo.InvariantCulture),
        }, verify: false, ct);

    private async Task<NationalAddressProviderResult> SendAsync(string operation, string path, Dictionary<string, string?> query, bool verify, CancellationToken ct)
    {
        if (!Configured) return Fail(NationalAddressProviderOutcome.Failed, "not configured");
        query["language"] = string.Equals(_options.Spl.Language, "E", StringComparison.OrdinalIgnoreCase) ? "E" : "A";
        query["format"] = "JSON";
        query["encode"] = "utf8";
        query["api_key"] = _options.Spl.ApiKey;
        var url = $"{_options.Spl.BaseUrl.TrimEnd('/')}/{path}?" + string.Join("&", query
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value!.Trim())}"));

        try
        {
            var client = _http.CreateClient(HttpClientName);
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            switch (response.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                    _log.LogError("SPL national address {Operation}: the API key was rejected (401).", operation);
                    return Fail(NationalAddressProviderOutcome.Unauthorized, "HTTP 401 (invalid subscription key)");
                case HttpStatusCode.Forbidden:
                    _log.LogWarning("SPL national address {Operation}: subscription call limit reached (403).", operation);
                    return Fail(NationalAddressProviderOutcome.PlatformLimit, "HTTP 403 (call limit reached)");
                case HttpStatusCode.NotFound:
                    return new NationalAddressProviderResult { Outcome = NationalAddressProviderOutcome.NotFound, Found = verify ? false : null };
            }
            if (!response.IsSuccessStatusCode)
            {
                _log.LogWarning("SPL national address {Operation} failed with HTTP {Status}.", operation, (int)response.StatusCode);
                return Fail(NationalAddressProviderOutcome.Failed, $"HTTP {(int)response.StatusCode}");
            }
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            return Parse(doc.RootElement, verify);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            _log.LogWarning("SPL national address {Operation} timed out.", operation);
            return Fail(NationalAddressProviderOutcome.Failed, "timeout");
        }
        catch (HttpRequestException ex)
        {
            _log.LogWarning("SPL national address {Operation}: connection failed ({Error}).", operation, ex.HttpRequestError);
            return Fail(NationalAddressProviderOutcome.Failed, $"connection failed ({ex.HttpRequestError})");
        }
        catch (JsonException)
        {
            _log.LogWarning("SPL national address {Operation}: response was not valid JSON.", operation);
            return Fail(NationalAddressProviderOutcome.Failed, "invalid response");
        }
    }

    /// <summary>الغلاف الموثق: success, statusdescription, totalSearchResults, Addresses[]؛ والتحقق: addressfound.</summary>
    internal static NationalAddressProviderResult Parse(JsonElement root, bool verify)
    {
        if (root.ValueKind != JsonValueKind.Object) return Fail(NationalAddressProviderOutcome.Failed, "invalid response");
        if (Prop(root, "success") is { } success && AsBool(success) == false)
            return Fail(NationalAddressProviderOutcome.Failed, "success=false: " + Clip(AsString(Prop(root, "statusdescription")), 120));

        if (verify)
        {
            var found = Prop(root, "addressfound") is { } f ? AsBool(f) : null;
            if (found == null) return Fail(NationalAddressProviderOutcome.Failed, "invalid response (no addressfound)");
            return new NationalAddressProviderResult
            {
                Outcome = found.Value ? NationalAddressProviderOutcome.Ok : NationalAddressProviderOutcome.NotFound, Found = found,
            };
        }

        var addresses = new List<NationalAddressDto>();
        if (Prop(root, "Addresses") is { ValueKind: JsonValueKind.Array } list)
            foreach (var a in list.EnumerateArray())
                if (a.ValueKind == JsonValueKind.Object) addresses.Add(MapAddress(a));
        return new NationalAddressProviderResult
        {
            Outcome = addresses.Count > 0 ? NationalAddressProviderOutcome.Ok : NationalAddressProviderOutcome.NotFound, Addresses = addresses,
        };
    }

    private static NationalAddressDto MapAddress(JsonElement a)
    {
        decimal? lat = AsDecimal(Prop(a, "Latitude")), lng = AsDecimal(Prop(a, "Longitude"));
        // ObjLatLng الموثق: «[ObjectId] [Longitude] [Latitude] [Minx] [Miny] [Maxx] [Maxy]»
        if ((lat == null || lng == null || (lat == 0 && lng == 0)) && AsString(Prop(a, "ObjLatLng")) is { } packed)
        {
            var parts = packed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3
                && decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var x)
                && decimal.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                (lat, lng) = (y, x);
        }
        if (lat is < -90 or > 90 || lng is < -180 or > 180 || (lat == 0 && lng == 0)) (lat, lng) = (null, null);
        return new NationalAddressDto
        {
            BuildingNo = AsString(Prop(a, "BuildingNumber")), Street = AsString(Prop(a, "Street")), District = AsString(Prop(a, "District")),
            City = AsString(Prop(a, "City")), Region = AsString(Prop(a, "RegionName")), PostalCode = AsString(Prop(a, "PostCode")),
            AdditionalNo = AsString(Prop(a, "AdditionalNumber")), Line1 = AsString(Prop(a, "Address1")), Line2 = AsString(Prop(a, "Address2")),
            Latitude = lat is decimal la ? Math.Round(la, 6) : null, Longitude = lng is decimal lo ? Math.Round(lo, 6) : null,
        };
    }

    private static JsonElement? Prop(JsonElement obj, string name)
    {
        foreach (var p in obj.EnumerateObject())
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p.Value;
        return null;
    }

    private static string? AsString(JsonElement? e) => e switch
    {
        { ValueKind: JsonValueKind.String } s => string.IsNullOrWhiteSpace(s.GetString()) ? null : s.GetString()!.Trim(),
        { ValueKind: JsonValueKind.Number } n => n.GetRawText(),
        _ => null,
    };

    private static bool? AsBool(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => bool.TryParse(e.GetString(), out var b) ? b : null,
        _ => null,
    };

    private static decimal? AsDecimal(JsonElement? e)
        => AsString(e) is { } s && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;

    private static string? Clip(string? v, int max) => v == null ? null : v.Length <= max ? v : v[..max];

    private static NationalAddressProviderResult Fail(NationalAddressProviderOutcome outcome, string error)
        => new() { Outcome = outcome, Error = error };
}
