namespace ERP.Core.DTOs.Shared;

public class UpdateProfileDto
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    /// <summary>بريد دخول جديد (null = بلا تغيير). تغييره يتطلب <see cref="CurrentPassword"/>.</summary>
    public string? Email { get; set; }
    /// <summary>كلمة المرور الحالية: مطلوبة عند تغيير البريد فقط.</summary>
    public string? CurrentPassword { get; set; }
}
