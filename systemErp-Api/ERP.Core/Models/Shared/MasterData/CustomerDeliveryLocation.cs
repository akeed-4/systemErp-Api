
namespace ERP.Core.Models.Shared;

/// <summary>
/// عنوان للعميل (عناوين متعددة، وعنوان افتراضي فعال واحد) بحقول العنوان الوطني. العنوان المستخدم في فاتورة أو بيان تسليم
/// يُعطَّل ولا يُحذف، والمستند يحفظ لقطة مستقلة منه لا تتغير بتعديله لاحقاً. عنوان بطاقة العميل يبقى عنوان المشتري للهيئة.
/// </summary>
public class CustomerDeliveryLocation : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>سطر العنوان المقروء؛ يُركَّب من حقول العنوان الوطني إن تُرك فارغاً.</summary>
    public string Address { get; set; } = string.Empty;
    /// <summary>العنوان المختصر للعنوان الوطني (4 حروف + 4 أرقام).</summary>
    public string? ShortAddress { get; set; }
    /// <summary>رمز الدولة ISO 3166-1 alpha-2.</summary>
    public string Country { get; set; } = "SA";
    public string? City { get; set; }
    public string? District { get; set; }
    public string? Street { get; set; }
    public string? BuildingNo { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
    /// <summary>رابط الموقع على الخريطة (http/https)؛ الإحداثيات الفارغة تُستخرج منه إن حملها.</summary>
    public string? LocationUrl { get; set; }
    /// <summary><see cref="AddressVerificationStatuses"/>.</summary>
    public string VerificationStatus { get; set; } = AddressVerificationStatuses.Unverified;
    public DateTime? VerifiedAt { get; set; }
    /// <summary><see cref="AddressSources"/>.</summary>
    public string Source { get; set; } = AddressSources.Manual;
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Notes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}
