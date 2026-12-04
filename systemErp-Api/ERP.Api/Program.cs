using System.Text;
using ERP.Api.Infrastructure;
using ERP.Service;
using ERP.Service.Data;
using ERP.Service.Services.Shared;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// كل نقاط النهاية تتطلب مصادقة افتراضياً؛ [AllowAnonymous] فقط على الدخول وتسجيل المنشأة واستعادة كلمة المرور.
builder.Services.AddControllers(o =>
    {
        o.ModelBinderProviders.Insert(0, new DataSourceLoadOptionsBinderProvider()); // خيارات DevExtreme من الـ query string
        o.ModelBinderProviders.Insert(0, new SnakeCaseEnumModelBinderProvider()); // قيم Enum بصيغة snake_case في الـ query string (مثل kind=purchase_return)
        o.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));
        o.Filters.Add<EmployeeRoleGateFilter>(); // دور «موظف» محصور في مسارات بوابة الخدمة الذاتية
        o.Filters.Add<SubscriptionGateFilter>(); // بوابة الاشتراك: الحالة والوحدات المرخّصة
        o.Filters.Add<ApprovalSubmissionHeaderFilter>(); // «تم الحفظ وأُرسل للاعتماد إلى...» لمن قدّم مستنداً لا يملك اعتماده
    })
    .AddJsonOptions(o => JsonConfiguration.Apply(o.JsonSerializerOptions))
    .ConfigureApiBehaviorOptions(o =>
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var errors = ctx.ModelState.Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(x => string.IsNullOrEmpty(x.ErrorMessage) ? string.Format(Messages.InvalidFieldValue, e.Key) : x.ErrorMessage)).ToList();
            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(ApiResponse<object>.Fail(400, Messages.InvalidRequestData, errors));
        });
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(o => JsonConfiguration.Apply(o.SerializerOptions));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "ERP API", Version = "v1" });
    c.CustomSchemaIds(t => t.FullName!.Replace("ERP.Core.", "").Replace('+', '.'));
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization", In = ParameterLocation.Header, Type = SecuritySchemeType.Http, Scheme = "bearer",
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() },
    });
});

// الخدمات وقاعدة البيانات (SQL Server)
builder.Services.AddErpServices(builder.Configuration);
builder.Services.AddHostedService<ZatcaScheduledSubmissionWorker>();
builder.Services.AddHostedService<StorageMaintenanceWorker>();

// JWT
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException(Messages.JwtKeyNotConfigured);

// حساب Paymob الخاص بالمنصة (اشتراكات المنشآت): مفاتيح وضع الاختبار في التطوير، والمفاتيح الحية في الإنتاج
var paymob = builder.Configuration.GetSection(PaymobOptions.Section).Get<PaymobOptions>() ?? new PaymobOptions();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
        };
        o.MapInboundClaims = false; // نبقي أسماء المطالبات كما أصدرناها
        o.Events = new JwtBearerEvents
        {
            OnChallenge = async ctx =>
            {
                ctx.HandleResponse();
                ctx.Response.StatusCode = 401;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                await ctx.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(401, Messages.LoginRequired));
            },
        };
    });
builder.Services.AddAuthorization();

// حدّ محاولات نقاط الهوية العامة (دخول، تسجيل منشأة، استعادة كلمة المرور) لكل عنوان IP في الدقيقة؛ 0 = بلا حد
var authRateLimit = builder.Configuration.GetValue("Auth:RateLimitPerMinute", 20);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthRateLimit.Policy, http => authRateLimit <= 0
        ? System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("unlimited")
        : System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions { PermitLimit = authRateLimit, Window = TimeSpan.FromMinutes(1) }));
});

// CORS: أصول الواجهة المسموحة من الإعدادات فقط (Cors:Origins). تُقرأ عند كل طلب، فتعديل appsettings.json
// على السرفر يسري فوراً بلا إعادة تشغيل (reloadOnChange).
var corsConfig = builder.Configuration;
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .SetIsOriginAllowed(origin => (corsConfig.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>())
        .Any(a => string.Equals(a.Trim().TrimEnd('/'), origin, StringComparison.OrdinalIgnoreCase)))
    .AllowAnyHeader().AllowAnyMethod().WithExposedHeaders(ApprovalSubmissionHeaderFilter.HeaderName)));

var app = builder.Build();

// خلف وسيط عكسي: عنوان العميل والبروتوكول الحقيقيان من ترويسات X-Forwarded-* (من الوسطاء الموثوقين فقط)
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
});
if (!app.Environment.IsDevelopment()) app.UseHsts();

if (app.Environment.IsProduction() && !app.Services.GetRequiredService<IServiceProviderIsService>().IsService(typeof(DataProtectionKeysDbContext))
    && string.IsNullOrWhiteSpace(app.Configuration["DataProtection:KeysPath"]))
    app.Logger.LogWarning("مفاتيح تشفير أسرار بوابات الدفع ليست في القاعدة ولا في DataProtection:KeysPath: محفوظة على هذا السرفر فقط وتضيع عند نقله أو إعادة بنائه.");
// مفاتيح حساب المنصة قد تُحفظ من لوحة مدير المنصة؛ أما روابط الإشعار والعودة فمن هنا وحدها
if (string.IsNullOrWhiteSpace(paymob.PublicApiUrl) || string.IsNullOrWhiteSpace(paymob.FrontendUrl))
    app.Logger.LogWarning("Paymob:PublicApiUrl/FrontendUrl غير مضبوطين: كل الدفع الإلكتروني (الاشتراكات وروابط الفواتير ونقطة البيع) متوقف حتى يُضبطا.");

// تنسيق الأرقام والتواريخ ثابت (ميلادي وأرقام لاتينية) مهما كانت إعدادات المنطقة في السرفر: سرفر بإعداد عربي (ar-SA)
// يجعل التقويم الافتراضي هجرياً، فتخرج التواريخ المنسَّقة نصاً (الفترات، التقارير، المستندات) بالهجري.
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

// لغة الرسائل من Accept-Language (ar افتراضياً | en). تُضبط لغة الواجهة فقط (UICulture)، وتنسيق الأرقام والتواريخ
// ثابت (InvariantCulture). تسبق معالج الأخطاء لأن الثقافة المضبوطة داخل middleware لاحق لا تعود إليه.
app.UseRequestLocalization(o =>
{
    var server = System.Globalization.CultureInfo.InvariantCulture;
    o.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(server, new System.Globalization.CultureInfo("ar"));
    o.SupportedCultures = new[] { server };
    o.SupportedUICultures = new[] { new System.Globalization.CultureInfo("ar"), new System.Globalization.CultureInfo("en") };
    o.RequestCultureProviders = new[] { new Microsoft.AspNetCore.Localization.AcceptLanguageHeaderRequestCultureProvider() };
});
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseMiddleware<SessionValidationMiddleware>(); // الجلسة الواحدة: رمز جلسة مستبدلة يُرفض قبل أي عمل
app.UseMiddleware<WarehouseSessionMiddleware>();
app.UseAuthorization();
app.MapControllers();

// ترحيل قاعدة البيانات تلقائياً فقط عند التفعيل الصريح (Database:AutoMigrate=true)؛ افتراضياً يدوي عبر dotnet ef.
if (app.Configuration.GetValue<bool>("Database:AutoMigrate"))
{
    using var scope = app.Services.CreateScope();
    // المهاجرات مسجّلة على ErpDbContext: تُطبَّق على القاعدة المشتركة (والمستقلة تُطبَّق عند تجهيزها)
    var catalog = scope.ServiceProvider.GetRequiredService<ErpDbContext>().Catalog;
    // هجرات ترحيل البيانات (مراجع الحسابات بالمعرّف) قد تتجاوز المهلة الافتراضية على القواعد الكبيرة
    catalog.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
    catalog.Database.Migrate();
}

// مفاتيح التشفير في جدول DataProtectionKeys: تُنقل إليه مفاتيح المجلد القديم (DataProtection:KeysPath) قبل أول استخدام،
// فلا يُنشأ مفتاح جديد يتجاهلها. الفشل (جدول غير مُرحَّل مثلاً) يُسجَّل ولا يوقف التشغيل.
try
{
    var imported = await ServiceCollectionExtensions.ImportLegacyDataProtectionKeysAsync(app.Services, app.Configuration);
    if (imported > 0) app.Logger.LogInformation("نُقل {Count} مفتاح تشفير من مجلد DataProtection:KeysPath إلى جدول DataProtectionKeys.", imported);
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "تعذّر نقل مفاتيح التشفير القديمة إلى جدول DataProtectionKeys (هل رُحّلت القاعدة؟).");
}

app.Run();

public partial class Program { } // للاختبارات التكاملية
