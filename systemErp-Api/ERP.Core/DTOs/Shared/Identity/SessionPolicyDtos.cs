namespace ERP.Core.DTOs.Shared;

/// <summary>سياسة الدخول من جهاز واحد للمنشأة: الفعلية، واختيار المنشأة، وحدود المنصة.</summary>
public class SessionPolicyDto
{
    /// <summary>السياسة السارية الآن على مستخدمي المنشأة.</summary>
    public bool SingleSessionEnabled { get; set; }
    /// <summary>اختيار المنشأة؛ فارغ = تتبع السياسة الافتراضية للمنصة.</summary>
    public bool? TenantChoice { get; set; }
    public bool PlatformDefault { get; set; }
    /// <summary>false = المنصة ثبّتت السياسة، فلا يُقبل اختيار المنشأة.</summary>
    public bool TenantMayOverride { get; set; }
}

public class UpdateSessionPolicyDto
{
    /// <summary>true/false اختيار المنشأة؛ فارغ = العودة إلى السياسة الافتراضية للمنصة.</summary>
    public bool? SingleSessionEnabled { get; set; }
}
