namespace ERP.Core.DTOs.Shared;

public class CustomerDeliveryLocationDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? ShortAddress { get; set; }
    public string Country { get; set; } = "SA";
    public string? Street { get; set; }
    public string? BuildingNo { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
    public string? LocationUrl { get; set; }
    /// <summary>unverified | verified | not_found | failed (يحسبها الخادم).</summary>
    public string VerificationStatus { get; set; } = "unverified";
    public DateTime? VerifiedAt { get; set; }
    /// <summary>manual | customer_card | map | spl.</summary>
    public string Source { get; set; } = "manual";
    public string? City { get; set; }
    public string? District { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Notes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
    /// <summary>استُخدم في بيان تسليم: الحذف يعطّله بدلاً من حذفه.</summary>
    public bool IsUsed { get; set; }
}

public class SaveCustomerDeliveryLocationDto
{
    public string Name { get; set; } = string.Empty;
    /// <summary>سطر العنوان؛ فارغ = يُركَّب من حقول العنوان الوطني.</summary>
    public string? Address { get; set; }
    public string? ShortAddress { get; set; }
    public string? Country { get; set; }
    public string? Street { get; set; }
    public string? BuildingNo { get; set; }
    public string? PostalCode { get; set; }
    public string? AdditionalNo { get; set; }
    public string? LocationUrl { get; set; }
    /// <summary>manual | customer_card | map؛ «spl» لا يُقبل من الواجهة.</summary>
    public string? Source { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Notes { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>نتيجة بحث جغرافي من المزود المجاني عبر وكيل الخادم.</summary>
public class GeocodeResultDto
{
    public string DisplayName { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
}
