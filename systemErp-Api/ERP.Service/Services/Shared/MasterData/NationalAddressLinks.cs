using System.Globalization;
using System.Text.RegularExpressions;

namespace ERP.Service.Services.Shared;

/// <summary>
/// العنوان المختصر للعنوان الوطني ورابط موقع العميل على الخريطة: تطبيع وتحقق واستخراج الإحداثيات من الرابط حين تكون فيه.
/// </summary>
public static partial class NationalAddressLinks
{
    public const int MaxUrlLength = 1000;

    /// <summary>العنوان المختصر: 4 حروف لاتينية + 4 أرقام (مثل RRRD2929)، تُزال المسافات والشرطات ويُكبَّر.</summary>
    public static string? NormalizeShortAddress(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return new string(value.Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray()).ToUpperInvariant();
    }

    public static bool IsValidShortAddress(string? normalized)
        => normalized is null || ShortAddressPattern().IsMatch(normalized);

    /// <summary>الرابط بلا مسافات طرفية، والفارغ null.</summary>
    public static string? NormalizeUrl(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>رابط مطلق http/https بطول معقول (لا يُقبل javascript: ولا نص حر).</summary>
    public static bool IsValidUrl(string? normalized)
        => normalized is null
           || (normalized.Length <= MaxUrlLength
               && Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
               && !string.IsNullOrEmpty(uri.Host));

    /// <summary>
    /// الإحداثيات من رابط الخريطة إن وُجدت فيه: <c>@lat,lng</c> أو <c>!3dlat!4dlng</c> أو <c>q=/query=/ll=/daddr=/destination=lat,lng</c>.
    /// الروابط المختصرة (maps.app.goo.gl) لا تحمل إحداثيات فتُعاد null ويبقى الرابط وحده.
    /// </summary>
    public static (decimal Latitude, decimal Longitude)? TryParseCoordinates(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var text = Uri.UnescapeDataString(url);
        foreach (var pattern in new[] { PinPattern(), QueryPattern(), AtPattern() })
        {
            var m = pattern.Match(text);
            if (!m.Success) continue;
            if (decimal.TryParse(m.Groups["lat"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
                && decimal.TryParse(m.Groups["lng"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng)
                && lat is >= -90 and <= 90 && lng is >= -180 and <= 180)
                return (Math.Round(lat, 6), Math.Round(lng, 6));
        }
        return null;
    }

    /// <summary>سطر عنوان مقروء من حقول العنوان الوطني (للطباعة ولقطة بيان التسليم).</summary>
    public static string? Compose(string? shortAddress, string? buildingNo, string? street, string? district, string? city, string? postalCode, string? additionalNo)
    {
        var parts = new List<string>();
        void Add(string? v) { if (!string.IsNullOrWhiteSpace(v)) parts.Add(v.Trim()); }
        Add(buildingNo); Add(street); Add(district); Add(city);
        var postal = string.Join("-", new[] { postalCode, additionalNo }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()));
        Add(postal);
        if (!string.IsNullOrWhiteSpace(shortAddress)) parts.Insert(0, shortAddress.Trim());
        return parts.Count == 0 ? null : string.Join("، ", parts);
    }

    [GeneratedRegex("^[A-Z]{4}[0-9]{4}$")]
    private static partial Regex ShortAddressPattern();

    [GeneratedRegex(@"!3d(?<lat>-?\d{1,2}(?:\.\d+)?)!4d(?<lng>-?\d{1,3}(?:\.\d+)?)")]
    private static partial Regex PinPattern();

    [GeneratedRegex(@"[?&](?:q|query|ll|daddr|destination|center)=(?:loc:)?(?<lat>-?\d{1,2}(?:\.\d+)?)\s*,\s*(?<lng>-?\d{1,3}(?:\.\d+)?)")]
    private static partial Regex QueryPattern();

    [GeneratedRegex(@"@(?<lat>-?\d{1,2}(?:\.\d+)?),(?<lng>-?\d{1,3}(?:\.\d+)?)")]
    private static partial Regex AtPattern();
}
