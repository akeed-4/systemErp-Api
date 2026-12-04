using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;

namespace ERP.Api.Infrastructure;

/// <summary>
/// الجلسة الواحدة على مستوى الخادم: بعد تحديد المنشأة، الطلب المصادَق برمز جلسة استُبدلت (دخول من جهاز آخر) يُرفض بـ 401
/// قبل أي قراءة أو حفظ، ولو كان الـ JWT نفسه ما زال صالحاً. الرمز SESSION_REPLACED في Errors يعرّف الواجهة بالسبب.
/// </summary>
public class SessionValidationMiddleware
{
    public const string ReplacedCode = "SESSION_REPLACED";
    private readonly RequestDelegate _next;
    public SessionValidationMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ISessionPolicyService sessions)
    {
        if (context.User.Identity?.IsAuthenticated == true && !await sessions.IsCurrentSessionValidAsync(context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(401, Messages.SessionReplaced, new List<string> { ReplacedCode }));
            return;
        }
        await _next(context);
    }
}
