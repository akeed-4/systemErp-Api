using System.Collections.Concurrent;

namespace ERP.Service.Services.Shared;

/// <summary>
/// إعدادات تكامل العنوان الوطني (القسم <c>NationalAddress</c>). المفتاح يُضبط في أسرار الخادم أو متغير البيئة
/// <c>NationalAddress__Spl__ApiKey</c> فقط: لا في قاعدة بيانات ولا في الواجهة. بلا مفتاح = الوضع اليدوي وحده.
/// </summary>
public sealed class NationalAddressOptions
{
    public const string Section = "NationalAddress";
    public SplOptions Spl { get; set; } = new();
    /// <summary>مدة التخزين المؤقت للنتائج (بالساعات) إلى أن تؤكد سبل شروطه.</summary>
    public int CacheHours { get; set; } = 24;
    /// <summary>عدد الإخفاقات المتتالية التي توقف الإرسال مؤقتاً.</summary>
    public int BreakerFailures { get; set; } = 5;
    public int BreakerMinutes { get; set; } = 5;

    public sealed class SplOptions
    {
        /// <summary>الأساس الموثق: https://apina.address.gov.sa/NationalAddress (ثم v3.1/address/...).</summary>
        public string BaseUrl { get; set; } = "https://apina.address.gov.sa/NationalAddress";
        public string ApiKey { get; set; } = string.Empty;
        public int TimeoutSeconds { get; set; } = 10;
        /// <summary>حد الباقة في الدقيقة للمنصة كلها (الباقة المبدئية 5).</summary>
        public int MaxPerMinute { get; set; } = 5;
        /// <summary>حد الباقة في الأسبوع للمنصة كلها (الباقة المبدئية 100)؛ 0 = بلا حد.</summary>
        public int MaxPerWeek { get; set; } = 100;
        /// <summary>لغة النتائج: A عربي (الافتراضي الموثق) أو E.</summary>
        public string Language { get; set; } = "A";
    }

    public bool Configured => !string.IsNullOrWhiteSpace(Spl.ApiKey)
        && Uri.TryCreate(Spl.BaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    public string? Host => Uri.TryCreate(Spl.BaseUrl, UriKind.Absolute, out var uri) ? uri.Host : null;
}

/// <summary>
/// بوابة الإرسال للمنصة كلها (مفردة في العملية): حد الطلبات في الدقيقة، وقاطع يوقف الإرسال مؤقتاً بعد إخفاقات متتالية
/// أو عند رفض سبل (حد الاشتراك أو المفتاح)، وآخر خطأ للوحة المنصة، وتنبيه بلوغ الحد مرة لكل منشأة في الشهر.
/// </summary>
public sealed class NationalAddressGate
{
    private readonly object _lock = new();
    private readonly Queue<DateTime> _calls = new();
    private readonly HashSet<(Guid Tenant, int Month)> _alerted = new();
    private int _failures;
    private DateTime? _openUntil;

    public string? LastError { get; private set; }
    public DateTime? LastErrorAt { get; private set; }

    public DateTime? OpenUntil
    {
        get { lock (_lock) return _openUntil is { } until && until > DateTime.UtcNow ? until : null; }
    }

    /// <summary>يحجز مكاناً ضمن حد الدقيقة؛ false = مشغول الآن.</summary>
    public bool TryAcquire(int maxPerMinute)
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;
            while (_calls.Count > 0 && now - _calls.Peek() >= TimeSpan.FromMinutes(1)) _calls.Dequeue();
            if (maxPerMinute > 0 && _calls.Count >= maxPerMinute) return false;
            _calls.Enqueue(now);
            return true;
        }
    }

    public void Succeeded()
    {
        lock (_lock) _failures = 0;
    }

    public void Failed(NationalAddressProviderOutcome outcome, string? error, int threshold, TimeSpan openFor)
    {
        lock (_lock)
        {
            LastError = error; LastErrorAt = DateTime.UtcNow;
            var now = DateTime.UtcNow;
            // حد الاشتراك أو مفتاح مرفوض: لا فائدة من الإرسال قبل تدخل المنصة
            if (outcome == NationalAddressProviderOutcome.PlatformLimit) { _openUntil = now.AddHours(1); return; }
            if (outcome == NationalAddressProviderOutcome.Unauthorized) { _openUntil = now.AddMinutes(15); return; }
            if (++_failures >= Math.Max(1, threshold)) { _openUntil = now.Add(openFor); _failures = 0; }
        }
    }

    /// <summary>true أول مرة فقط لكل منشأة وشهر (لتسجيل التنبيه مرة).</summary>
    public bool MarkAlerted(Guid tenantId, int month)
    {
        lock (_lock) return _alerted.Add((tenantId, month));
    }
}

/// <summary>
/// التخزين المؤقت للنتائج (مشترك للمنصة بلا ربط بأي منشأة، بمدة من الإعدادات) و«الأدلة»: عناوين أكّد سبل وجودها مؤخراً
/// بمفتاح (رقم المبنى، الرمز البريدي، الرقم الإضافي). الأدلة تجعل حفظ عنوان أو مستند بالحقول نفسها «محققاً» دون طلب جديد.
/// </summary>
public sealed class NationalAddressCache
{
    private const int MaxEntries = 5000;
    private readonly ConcurrentDictionary<string, (DateTime At, NationalAddressResultDto Result)> _results = new();
    private readonly ConcurrentDictionary<string, (DateTime At, NationalAddressDto? Address)> _evidence = new();
    private readonly TimeSpan _ttl;

    public NationalAddressCache(Microsoft.Extensions.Options.IOptions<NationalAddressOptions> options)
        => _ttl = TimeSpan.FromHours(Math.Clamp(options.Value.CacheHours, 0, 24 * 30));

    public bool TryGet(string key, out NationalAddressResultDto result)
    {
        result = null!;
        if (_ttl <= TimeSpan.Zero || !_results.TryGetValue(key, out var hit)) return false;
        if (DateTime.UtcNow - hit.At >= _ttl) { _results.TryRemove(key, out _); return false; }
        result = Copy(hit.Result, fromCache: true);
        return true;
    }

    public void Set(string key, NationalAddressResultDto result)
    {
        if (_ttl <= TimeSpan.Zero) return;
        Prune(_results);
        _results[key] = (DateTime.UtcNow, Copy(result, fromCache: false));
    }

    public void RecordVerified(string? buildingNo, string? postalCode, string? additionalNo)
    {
        if (EvidenceKey(buildingNo, postalCode, additionalNo) is not { } key) return;
        Prune(_evidence);
        _evidence.AddOrUpdate(key, (DateTime.UtcNow, null), (_, old) => (DateTime.UtcNow, old.Address));
    }

    public void RecordAddresses(IEnumerable<NationalAddressDto> addresses)
    {
        foreach (var a in addresses)
            if (EvidenceKey(a.BuildingNo, a.PostalCode, a.AdditionalNo) is { } key)
            {
                Prune(_evidence);
                _evidence[key] = (DateTime.UtcNow, a);
            }
    }

    /// <summary>أكّد سبل هذا العنوان خلال مدة التخزين.</summary>
    public bool IsVerified(string? buildingNo, string? postalCode, string? additionalNo)
        => EvidenceKey(buildingNo, postalCode, additionalNo) is { } key && _evidence.TryGetValue(key, out var e) && DateTime.UtcNow - e.At < Ttl;

    /// <summary>بيانات العنوان كما أعادها سبل (من البحث) إن وُجدت.</summary>
    public NationalAddressDto? Find(string? buildingNo, string? postalCode, string? additionalNo)
        => EvidenceKey(buildingNo, postalCode, additionalNo) is { } key && _evidence.TryGetValue(key, out var e) && DateTime.UtcNow - e.At < Ttl
            ? e.Address : null;

    private TimeSpan Ttl => _ttl <= TimeSpan.Zero ? TimeSpan.FromMinutes(30) : _ttl;

    private static string? EvidenceKey(string? buildingNo, string? postalCode, string? additionalNo)
    {
        static string? Digits(string? v, int n) => v?.Trim() is { Length: var l } t && l == n && t.All(char.IsAsciiDigit) ? t : null;
        return Digits(buildingNo, 4) is { } b && Digits(postalCode, 5) is { } p && Digits(additionalNo, 4) is { } a ? $"{b}|{p}|{a}" : null;
    }

    private void Prune<T>(ConcurrentDictionary<string, (DateTime At, T Value)> map)
    {
        if (map.Count < MaxEntries) return;
        foreach (var stale in map.Where(kv => DateTime.UtcNow - kv.Value.At >= Ttl).Select(kv => kv.Key).ToList()) map.TryRemove(stale, out _);
        if (map.Count >= MaxEntries)
            foreach (var oldest in map.OrderBy(kv => kv.Value.At).Take(map.Count / 4).Select(kv => kv.Key).ToList()) map.TryRemove(oldest, out _);
    }

    internal static NationalAddressResultDto Copy(NationalAddressResultDto r, bool fromCache) => new()
    {
        Status = r.Status, Reason = r.Reason, Message = r.Message, Found = r.Found, FromCache = fromCache, CheckedAt = r.CheckedAt,
        Addresses = r.Addresses.Select(a => new NationalAddressDto
        {
            BuildingNo = a.BuildingNo, Street = a.Street, District = a.District, City = a.City, Region = a.Region, PostalCode = a.PostalCode,
            AdditionalNo = a.AdditionalNo, Latitude = a.Latitude, Longitude = a.Longitude, Line1 = a.Line1, Line2 = a.Line2,
        }).ToList(),
    };
}
