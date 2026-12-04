using System.Security.Claims;
using ERP.Core.Contracts.Shared;
using Microsoft.AspNetCore.Http;

namespace ERP.Service.Services.Shared;

public class CurrentUser : ICurrentUser
{
    public const string TenantClaim = "tenant_id";
    public const string RoleIdClaim = "role_id";
    /// <summary>معرّف جلسة الدخول في الـ JWT؛ يُقارن بـ User.ActiveSessionId حين تفعّل المنشأة الدخول من جهاز واحد.</summary>
    public const string SessionClaim = "sid";

    private readonly ClaimsPrincipal? _principal;

    public CurrentUser(IHttpContextAccessor accessor) => _principal = accessor.HttpContext?.User;

    public bool IsAuthenticated => _principal?.Identity?.IsAuthenticated == true;
    public Guid? UserId => Guid.TryParse(_principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    public string? Name => _principal?.FindFirstValue(ClaimTypes.Name);
    public string? Email => _principal?.FindFirstValue("email") ?? _principal?.FindFirstValue(ClaimTypes.Email);
    public string? RoleId => _principal?.FindFirstValue(RoleIdClaim);
}
