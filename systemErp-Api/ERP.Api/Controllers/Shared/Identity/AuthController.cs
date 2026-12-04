using ERP.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ERP.Api.Controllers.Shared;

/// <summary>نقاط الهوية كما تستدعيها الواجهة تماماً: /api/v1/auth/*.</summary>
[Route("api/v1/auth")]
public class AuthController : ErpControllerBase
{
    private readonly IAuthService _auth;
    private readonly IUserService _users;
    private readonly ISessionPolicyService _sessions;

    public AuthController(IAuthService auth, IUserService users, ISessionPolicyService sessions)
    {
        _auth = auth; _users = users; _sessions = sessions;
    }

    // الاستجابة مسطّحة { success, message, token, user, tenant } كما يتوقعها auth.service.ts
    [AllowAnonymous, HttpPost("login"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
        => Ok(await _auth.LoginAsync(request, ct));

    [AllowAnonymous, HttpPost("RegisterCompany"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> RegisterCompany([FromBody] CompanyRegistrationRequestDto request, CancellationToken ct)
        => Ok(await _auth.RegisterCompanyAsync(request, ct));

    [AllowAnonymous, HttpPost("ForgotPassword/Request"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request, CancellationToken ct)
        => Ok(await _auth.RequestPasswordResetAsync(request, ct));

    [AllowAnonymous, HttpPost("ForgotPassword/VerifyOtp"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequestDto request, CancellationToken ct)
        => Ok(await _auth.VerifyResetOtpAsync(request, ct));

    [AllowAnonymous, HttpPost("ForgotPassword/Reset"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> Reset([FromBody] ResetPasswordRequestDto request, CancellationToken ct)
        => Ok(await _auth.ResetPasswordAsync(request, ct));

    /// <summary>رابط دعوة بوابة الموظف: بيانات صاحبه قبل تعيين كلمة المرور.</summary>
    [AllowAnonymous, HttpGet("Invite/{token}"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> Invite(string token, CancellationToken ct) => Success(await _auth.GetInviteAsync(token, ct));

    // الاستجابة مسطّحة كاستجابة الدخول: يعيّن كلمة المرور ويدخل مباشرة
    [AllowAnonymous, HttpPost("Invite/Accept"), EnableRateLimiting(AuthRateLimit.Policy)]
    public async Task<IActionResult> AcceptInvite([FromBody] AcceptInviteRequestDto request, CancellationToken ct)
        => Ok(await _auth.AcceptInviteAsync(request, ct));

    /// <summary>{ success, data: [users] } - يحمّلها الواجهة عند البدء لدمج مستخدمي المنشأة.</summary>
    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken ct) => Success(await _users.ListAsync(ct));

    /// <summary>تسجيل الخروج: يُنهي جلسة هذا الجهاز على الخادم إن كانت هي النشطة (لا يمس جلسة أحدث على جهاز آخر).</summary>
    [HttpPost("logout"), EmployeeSelfService]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _sessions.EndCurrentSessionAsync(ct);
        return Success(true);
    }

    [HttpGet("me"), EmployeeSelfService]
    public async Task<IActionResult> Me(CancellationToken ct) => Success(await _users.GetCurrentAsync(ct));

    [HttpPut("profile"), EmployeeSelfService]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto request, CancellationToken ct)
        => Success(await _users.UpdateProfileAsync(request, ct), Messages.ProfileUpdated);

    [HttpPost("ChangePassword"), EmployeeSelfService]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken ct)
        => Success(await _users.ChangePasswordAsync(request, ct));
}
