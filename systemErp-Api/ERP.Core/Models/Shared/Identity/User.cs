
namespace ERP.Core.Models.Shared;

public class User : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.Owner;
    /// <summary>دور مخصّص (<see cref="RoleDefinition"/>) تُقرأ منه الصلاحيات بدل الدور الأساسي.</summary>
    public Guid? CustomRoleId { get; set; }
    public string? AvatarInitials { get; set; }
    public string? AvatarUrl { get; set; }
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    /// <summary>
    /// الجلسة النشطة الوحيدة حين تفعّل المنشأة «الدخول من جهاز واحد»: يحمل الـ JWT معرّفها (sid)، ودخول جديد يستبدلها فيُرفض الرمز القديم.
    /// فارغ = لا جلسة مسجّلة (خروج، أو السياسة معطلة عند آخر دخول).
    /// </summary>
    public Guid? ActiveSessionId { get; set; }
    /// <summary>المواقع (المواقع/المعارض) المسموح له العمل فيها مفصولة بفواصل؛ فارغ = كل المواقع. المالك يرى كل المواقع دائماً.</summary>
    public string? AllowedWarehouseIds { get; set; }
    /// <summary>رمز المستخدم في أرقام المستندات عند الترقيم لكل مستخدم (U01، U02...): يُمنح تلقائياً عند أول مستند.</summary>
    public string? DocumentCode { get; set; }
}
