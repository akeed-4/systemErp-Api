using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;
using ERP.Service.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Service.Services.Shared;

public interface IJwtTokenService
{
    /// <summary>يصدر رمز الدخول؛ <paramref name="sessionId"/> معرّف الجلسة (sid) الذي يتحقق منه الخادم مع كل طلب عند تفعيل الجلسة الواحدة.</summary>
    (string Token, DateTime ExpiresAtUtc) Create(User user, Guid sessionId);
}
