namespace ERP.Core.Models.Shared;

/// <summary>أنواع مزودي التخزين. كل الأنواع السحابية تُخاطَب بطبقة S3 API واحدة؛ المحلي مجلد على الخادم.</summary>
public static class StorageProviderKinds
{
    public const string Local = "local";
    public const string External = "external"; // خادم تخزين مستقل متوافق مع S3 (MinIO مثلاً)
    public const string CloudflareR2 = "r2";
    public const string AmazonS3 = "s3";
    public const string BackblazeB2 = "b2";
    public static readonly string[] All = { Local, External, CloudflareR2, AmazonS3, BackblazeB2 };
}

/// <summary>عمليات سجل التخزين.</summary>
public static class StorageOperations
{
    public const string Upload = "upload";
    public const string Download = "download";
    public const string Delete = "delete";
    public const string Restore = "restore";
    public const string Purge = "purge";
    public const string Move = "move";
    public const string QuotaChanged = "quota_changed";
    public const string ProviderChanged = "provider_changed";
    public const string Failure = "failure";
    public const string QuotaExceeded = "quota_exceeded";
    public const string QuotaAlert = "quota_alert";
    public const string ServerAlert = "server_alert";
}

/// <summary>مزود تخزين على مستوى المنصة (قاعدة الدليل). المفاتيح مشفّرة بـ DataProtection ولا تُعاد للواجهة.</summary>
public class StorageProviderConfig
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = StorageProviderKinds.Local;
    /// <summary>عنوان الخدمة (S3) أو مسار المجلد الجذر (المحلي).</summary>
    public string? Endpoint { get; set; }
    public string? Bucket { get; set; }
    public string? Region { get; set; }
    public string? AccessKeyProtected { get; set; }
    public string? SecretKeyProtected { get; set; }
    /// <summary>سعة معروفة للمزود إن وُجدت (بايت).</summary>
    public long? CapacityBytes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastTestAt { get; set; }
    public bool? LastTestOk { get; set; }
    public string? LastTestMessage { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>حصة تخزين منشأة واستهلاكها (الدليل). المحجوز يُحسب ضمن الحد حتى يُثبَّت الرفع أو يُلغى.</summary>
public class TenantStorageQuota
{
    public Guid TenantId { get; set; }
    /// <summary>null = بلا حد.</summary>
    public long? QuotaBytes { get; set; }
    public long UsedBytes { get; set; }
    public long ReservedBytes { get; set; }
    public int FileCount { get; set; }
    /// <summary>مزود المنشأة؛ null = المزود الافتراضي.</summary>
    public Guid? ProviderId { get; set; }
    public bool ArchivingEnabled { get; set; } = true;
    /// <summary>آخر مستوى تنبيه أُطلق (0/50/75/90/100) لمنع تكرار التنبيه.</summary>
    public int LastAlertLevel { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>فهرس ملفات الأرشيف على مستوى المنصة: نسخة من بيانات المرفق الوصفية لبحث المدير والنقل والتقارير. المحتوى عند مزوده فقط.</summary>
public class StoredFile
{
    /// <summary>معرّف المرفق نفسه في قاعدة المنشأة.</summary>
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Source { get; set; } = "document";
    public string OwnerType { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Checksum { get; set; } = string.Empty;
    public string StorageProvider { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string? UploadedBy { get; set; }
    public Guid? UploadedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
    /// <summary>ok | missing | corrupt</summary>
    public string Health { get; set; } = "ok";
    public DateTime? CheckedAt { get; set; }
    /// <summary>مزود الوجهة لنقل معلّق؛ null = لا نقل.</summary>
    public string? MoveTarget { get; set; }
    public int MoveAttempts { get; set; }
    public string? MoveError { get; set; }
}

/// <summary>سجل عمليات التخزين (الدليل).</summary>
public class StorageOperationLog
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string Action { get; set; } = string.Empty;
    public Guid? FileId { get; set; }
    public string? FileName { get; set; }
    public long? Size { get; set; }
    public string? Provider { get; set; }
    public string? UserName { get; set; }
    public bool Success { get; set; } = true;
    public string? Message { get; set; }
    public DateTime OccurredAt { get; set; }
}

/// <summary>إعدادات التخزين والأرشفة (سطر واحد، Id = 1).</summary>
public class StorageSettings
{
    public int Id { get; set; } = 1;
    public int RetentionDays { get; set; } = 30;
    public int MonitorPercent { get; set; } = 50;
    public int NotifyPercent { get; set; } = 75;
    public int WarnPercent { get; set; } = 90;
    public int ServerAlertPercent { get; set; } = 85;
    /// <summary>حصة المنشأة الجديدة (بايت)؛ null = بلا حد.</summary>
    public long? DefaultQuotaBytes { get; set; } = 5L * 1024 * 1024 * 1024;
    public int MaxFileMb { get; set; } = 10;
    public string? LocalRootPath { get; set; }
}
