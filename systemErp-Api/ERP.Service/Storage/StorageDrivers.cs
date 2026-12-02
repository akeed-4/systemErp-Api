using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace ERP.Service.Storage;

/// <summary>
/// برامج تشغيل مزودي التخزين خارج قاعدة البيانات. مفتاح الملف فريد ولا يحوي اسمه الأصلي: <c>t/{منشأة}/{سنة}/{شهر}/{معرّف}</c>،
/// فتنعزل ملفات كل منشأة تحت بادئتها. خارج <c>ERP.Service.Services</c> عمداً فلا تُسجَّل بالحقن؛ تُبنى من إعداد المزود.
/// </summary>
public static class StorageDrivers
{
    public const string ProtectorPurpose = "ERP.Storage.Providers";

    /// <summary>معرّف المزود كما يُحفظ في سجل الملف (32 حرفاً).</summary>
    public static string ProviderId(Guid id) => id.ToString("N");

    public static string NewKey(Guid tenantId, Guid fileId, DateTime utcNow)
        => $"t/{tenantId:N}/{utcNow:yyyy}/{utcNow:MM}/{fileId:N}";

    public static IAttachmentStorage Create(StorageProviderConfig cfg, IDataProtector protector, Guid tenantId, TimeProvider clock, string? localRoot)
    {
        if (cfg.Kind == StorageProviderKinds.Local)
        {
            var root = string.IsNullOrWhiteSpace(cfg.Endpoint) ? localRoot : cfg.Endpoint;
            if (string.IsNullOrWhiteSpace(root)) root = Path.Combine(AppContext.BaseDirectory, "storage");
            return new LocalFileStorage(ProviderId(cfg.Id), root!, tenantId, clock);
        }
        string Unprotect(string? v) => string.IsNullOrEmpty(v) ? string.Empty : protector.Unprotect(v);
        return new S3CompatibleStorage(ProviderId(cfg.Id), EndpointOf(cfg), cfg.Bucket ?? string.Empty, RegionOf(cfg),
            Unprotect(cfg.AccessKeyProtected), Unprotect(cfg.SecretKeyProtected), tenantId, clock);
    }

    public static string RegionOf(StorageProviderConfig cfg)
        => !string.IsNullOrWhiteSpace(cfg.Region) ? cfg.Region!.Trim() : cfg.Kind == StorageProviderKinds.CloudflareR2 ? "auto" : "us-east-1";

    public static string EndpointOf(StorageProviderConfig cfg)
    {
        if (!string.IsNullOrWhiteSpace(cfg.Endpoint)) return cfg.Endpoint!.Trim().TrimEnd('/');
        var region = RegionOf(cfg);
        return cfg.Kind switch
        {
            StorageProviderKinds.AmazonS3 => $"https://s3.{region}.amazonaws.com",
            StorageProviderKinds.BackblazeB2 => $"https://s3.{region}.backblazeb2.com",
            _ => string.Empty,
        };
    }
}

/// <summary>حجز مساحة (خارج مساحة أسماء الخدمات فلا يُسجَّل بالحقن): التثبيت مرة واحدة، والتخلص دونه يلغي الحجز.</summary>
public sealed class StorageReservation : IStorageReservation
{
    private readonly Func<CancellationToken, Task> _commit;
    private readonly Func<Task> _cancel;
    private bool _done;

    public StorageReservation(Func<CancellationToken, Task> commit, Func<Task> cancel)
    {
        _commit = commit; _cancel = cancel;
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_done) return;
        _done = true;
        await _commit(ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_done) return;
        _done = true;
        await _cancel();
    }
}

/// <summary>مجلد على الخادم الحالي. المسار يُشتق من المفتاح بعد التحقق أنه داخل الجذر (لا خروج بـ ..).</summary>
public sealed class LocalFileStorage : IAttachmentStorage
{
    private readonly string _root;
    private readonly Guid _tenantId;
    private readonly TimeProvider _clock;

    public LocalFileStorage(string provider, string root, Guid tenantId, TimeProvider clock)
    {
        Provider = provider; _root = Path.GetFullPath(root); _tenantId = tenantId; _clock = clock;
    }

    public string Provider { get; }

    public async Task<string> StoreAsync(Guid attachmentId, byte[] content, CancellationToken ct = default)
    {
        var key = StorageDrivers.NewKey(_tenantId, attachmentId, _clock.GetUtcNow().UtcDateTime);
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        await File.WriteAllBytesAsync(temp, content, ct);
        File.Move(temp, path, overwrite: true);
        return key;
    }

    public async Task<byte[]> ReadAsync(string key, CancellationToken ct = default)
    {
        var path = PathOf(key);
        if (!File.Exists(path)) throw new NotFoundException(Messages.StorageFileNotFound);
        return await File.ReadAllBytesAsync(path, ct);
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
    {
        var path = PathOf(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        var full = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(_root, StringComparison.OrdinalIgnoreCase)) throw new NotFoundException(Messages.StorageFileNotFound);
        return full;
    }
}

/// <summary>
/// عميل S3 API موحّد (توقيع AWS SigV4، عناوين بنمط المسار) يخدم Amazon S3 وCloudflare R2 وBackblaze B2 وأي خادم متوافق (MinIO)،
/// فتغيير المزود إعداد لا تعديل برمجي. الاتصال HTTPS.
/// </summary>
public sealed class S3CompatibleStorage : IAttachmentStorage
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(5) };
    private readonly string _endpoint, _bucket, _region, _accessKey, _secretKey;
    private readonly Guid _tenantId;
    private readonly TimeProvider _clock;

    public S3CompatibleStorage(string provider, string endpoint, string bucket, string region, string accessKey, string secretKey,
        Guid tenantId, TimeProvider clock)
    {
        Provider = provider; _endpoint = endpoint; _bucket = bucket; _region = region; _accessKey = accessKey; _secretKey = secretKey;
        _tenantId = tenantId; _clock = clock;
    }

    public string Provider { get; }

    public async Task<string> StoreAsync(Guid attachmentId, byte[] content, CancellationToken ct = default)
    {
        var key = StorageDrivers.NewKey(_tenantId, attachmentId, _clock.GetUtcNow().UtcDateTime);
        await PutAsync(key, content, ct);
        return key;
    }

    public async Task PutAsync(string key, byte[] content, CancellationToken ct = default)
    {
        using var res = await SendAsync(HttpMethod.Put, key, content, ct);
        await EnsureAsync(res, ct);
    }

    public async Task<byte[]> ReadAsync(string key, CancellationToken ct = default)
    {
        using var res = await SendAsync(HttpMethod.Get, key, null, ct);
        if (res.StatusCode == HttpStatusCode.NotFound) throw new NotFoundException(Messages.StorageFileNotFound);
        await EnsureAsync(res, ct);
        return await res.Content.ReadAsByteArrayAsync(ct);
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        using var res = await SendAsync(HttpMethod.Delete, key, null, ct);
        if (res.StatusCode != HttpStatusCode.NotFound) await EnsureAsync(res, ct);
    }

    private static async Task EnsureAsync(HttpResponseMessage res, CancellationToken ct)
    {
        if (res.IsSuccessStatusCode) return;
        var body = await res.Content.ReadAsStringAsync(ct);
        var code = System.Text.RegularExpressions.Regex.Match(body, "<Code>([^<]+)</Code>").Groups[1].Value;
        throw new InvalidOperationException($"S3 {(int)res.StatusCode} {code}".Trim());
    }

    private Task<HttpResponseMessage> SendAsync(HttpMethod method, string key, byte[]? body, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_endpoint) || string.IsNullOrEmpty(_bucket))
            throw new InvalidOperationException(string.Format(Messages.StorageProviderInvalid, "Endpoint/Bucket"));
        var path = "/" + Uri.EscapeDataString(_bucket) + "/" + string.Join('/', key.Split('/').Select(Uri.EscapeDataString));
        var uri = new Uri(_endpoint + path);
        var now = _clock.GetUtcNow().UtcDateTime;
        var amzDate = now.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var date = amzDate[..8];
        var payloadHash = Hex(SHA256.HashData(body ?? Array.Empty<byte>()));
        var host = uri.IsDefaultPort ? uri.Host : $"{uri.Host}:{uri.Port}";

        const string signedHeaders = "host;x-amz-content-sha256;x-amz-date";
        var canonical = $"{method.Method}\n{uri.AbsolutePath}\n\nhost:{host}\nx-amz-content-sha256:{payloadHash}\nx-amz-date:{amzDate}\n\n{signedHeaders}\n{payloadHash}";
        var scope = $"{date}/{_region}/s3/aws4_request";
        var toSign = $"AWS4-HMAC-SHA256\n{amzDate}\n{scope}\n{Hex(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))}";
        var kDate = Hmac(Encoding.UTF8.GetBytes("AWS4" + _secretKey), date);
        var kSigning = Hmac(Hmac(Hmac(kDate, _region), "s3"), "aws4_request");
        var signature = Hex(Hmac(kSigning, toSign));

        var req = new HttpRequestMessage(method, uri);
        req.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        req.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);
        req.Headers.TryAddWithoutValidation("Authorization",
            $"AWS4-HMAC-SHA256 Credential={_accessKey}/{scope}, SignedHeaders={signedHeaders}, Signature={signature}");
        if (body != null)
        {
            req.Content = new ByteArrayContent(body);
            req.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        }
        return Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
    }

    private static byte[] Hmac(byte[] key, string data) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(data));
    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
}
