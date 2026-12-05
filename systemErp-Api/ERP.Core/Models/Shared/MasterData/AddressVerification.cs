namespace ERP.Core.Models.Shared;

/// <summary>
/// حالة التحقق من العنوان الوطني: تُحسب في الخادم ولا تُقبل من الواجهة. تعديل حقول العنوان الوطني يعيدها «غير محقق».
/// «محقق/غير موجود/فشل الاتصال» يكتبها تكامل العنوان الوطني (سبل) وحده.
/// </summary>
public static class AddressVerificationStatuses
{
    public const string Unverified = "unverified";
    public const string Verified = "verified";
    public const string NotFound = "not_found";
    public const string Failed = "failed";

    public static readonly string[] All = { Unverified, Verified, NotFound, Failed };
}

/// <summary>مصدر بيانات العنوان. «spl» يكتبه التكامل وحده؛ الواجهة ترسل اليدوي أو نسخ البطاقة أو الخريطة.</summary>
public static class AddressSources
{
    public const string Manual = "manual";
    public const string CustomerCard = "customer_card";
    public const string Map = "map";
    public const string Spl = "spl";

    /// <summary>ما يُقبل من الواجهة.</summary>
    public static readonly string[] ClientSettable = { Manual, CustomerCard, Map };
}
