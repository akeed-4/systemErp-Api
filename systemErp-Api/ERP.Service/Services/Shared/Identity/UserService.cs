using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP.Core.Contracts.Shared;
using ERP.Core.DTOs.Shared;
using ERP.Service.Data;
using ERP.Service.Services.Accounting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ERP.Service.Services.Shared;

public class UserService : IUserService
{
    private readonly ErpDbContext _db;
    private readonly ICurrentUser _current;
    private readonly IPasswordHasher<User> _hasher;

    public UserService(ErpDbContext db, ICurrentUser current, IPasswordHasher<User> hasher)
    {
        _db = db; _current = current; _hasher = hasher;
    }

    public async Task<List<UserDto>> ListAsync(CancellationToken ct = default)
    {
        var users = await _db.Set<User>().AsNoTracking().OrderBy(u => u.Name).ToListAsync(ct);
        var employees = await HrLinks.EmployeesOfUsersAsync(_db, users.Select(u => u.Id), ct);
        return users.Select(u => ToDto(u, employees.TryGetValue(u.Id, out var e) ? e : null)).ToList();
    }

    public async Task<UserDto> GetCurrentAsync(CancellationToken ct = default)
        => await GetAsync(_current.UserId ?? throw new UnauthorizedAppException(), ct);

    public async Task<UserDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Set<User>().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException(Messages.UserNotFound);
        return ToDto(user, await EmployeeOfAsync(user.Id, ct));
    }

    private async Task<Guid?> EmployeeOfAsync(Guid userId, CancellationToken ct)
        => (await HrLinks.EmployeesOfUsersAsync(_db, new[] { userId }, ct)).TryGetValue(userId, out var e) ? e : null;

    /// <summary>
    /// تغيير بريد الدخول: صالح وفريد عبر كل المنشآت (به يُعرف المستخدم عند الدخول)، ويُنسخ لملف الموظف المربوط
    /// حتى لا يُعاد ربط البوابة ببريد قديم. null أو البريد نفسه = بلا تغيير. true = تغيّر.
    /// </summary>
    private async Task<bool> ApplyEmailAsync(User user, string? email, Guid? employeeId, CancellationToken ct)
    {
        var next = email?.Trim().ToLower();
        if (string.IsNullOrEmpty(next) || next == user.Email.ToLower()) return false;
        if (!next.Contains('@') || next.Length > 256) throw new ValidationFailedException(Messages.EmailInvalid);
        if (await _db.Catalog.Set<User>().IgnoreQueryFilters().AnyAsync(u => u.Id != user.Id && u.Email.ToLower() == next, ct))
            throw new ConflictException(Messages.EmailAlreadyRegistered);
        user.Email = next;
        if (employeeId is { } eid && await _db.Set<ERP.Core.Models.Accounting.Employee>().FirstOrDefaultAsync(e => e.Id == eid, ct) is { } emp)
            emp.Email = next;
        return true;
    }

    /// <summary>اسم المستخدم المربوط بموظف يُدار من ملف الموظف: تغييره هنا مرفوض (إرسال الاسم نفسه مقبول).</summary>
    private static void EnsureNameNotManagedByHr(User user, Guid? employeeId, string? name)
    {
        if (employeeId != null && !string.IsNullOrWhiteSpace(name) && name.Trim() != user.Name)
            throw new ValidationFailedException(Messages.UserNameManagedByHr);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequestDto r, CancellationToken ct = default)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(r.Name)) errors.Add(Messages.NameRequired);
        if (string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@')) errors.Add(Messages.EmailInvalid);
        if (r.Password is null || r.Password.Length < 8) errors.Add(Messages.PasswordMin8);
        if (r.Role == UserRole.Owner) errors.Add(Messages.CannotCreateSecondOwner);
        if (errors.Count > 0) throw new ValidationFailedException(errors[0], errors);
        var role = await ResolveCustomRoleAsync(r.CustomRoleId, ct);

        var email = r.Email.Trim().ToLower();
        if (await _db.Catalog.Set<User>().IgnoreQueryFilters().AnyAsync(u => u.Email.ToLower() == email, ct))
            throw new ConflictException(Messages.EmailAlreadyRegistered);

        var sub = await _db.Set<Subscription>().OrderByDescending(s => s.StartDate).FirstOrDefaultAsync(ct);
        // حسابات بوابة الموظف لا تُحسب من مقاعد المستخدمين في الاشتراك
        if (sub != null && await _db.Set<User>().CountAsync(u => u.IsActive && u.Role != UserRole.Employee, ct) >= sub.MaxUsers)
            throw new ConflictException(Messages.UserLimitReached);

        var user = new User
        {
            Name = r.Name.Trim(), Email = email, Phone = r.Phone, Role = role?.BaseRole ?? r.Role, CustomRoleId = role?.Id,
            JobTitle = r.JobTitle, Department = r.Department, AvatarInitials = AuthService.Initials(r.Name),
        };
        user.AllowedWarehouseIds = await SitesCsvAsync(r.AllowedWarehouseIds, ct);
        user.PasswordHash = _hasher.HashPassword(user, r.Password!);
        _db.Add(user);
        await _db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequestDto r, CancellationToken ct = default)
    {
        var user = await _db.Set<User>().FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException(Messages.UserNotFound);
        if (user.Role == UserRole.Owner && (r.Role != UserRole.Owner || !r.IsActive))
            throw new ConflictException(Messages.CannotChangeOrDeactivateOwner);
        if (r.Role == UserRole.Owner && user.Role != UserRole.Owner)
            throw new ConflictException(Messages.CannotAssignOwnerRole);
        if (string.IsNullOrWhiteSpace(r.Name)) throw new ValidationFailedException(Messages.NameRequired);
        var employeeId = await EmployeeOfAsync(user.Id, ct);
        EnsureNameNotManagedByHr(user, employeeId, r.Name);
        // المالك يبقى مالكاً بلا دور مخصّص؛ والدور المخصّص المعطّل يبقى لمن عليه أصلاً ولا يُسند لغيره
        var role = user.Role == UserRole.Owner ? null : await ResolveCustomRoleAsync(r.CustomRoleId, ct, keepFor: user.CustomRoleId);
        // بريد المالك (بريد دخول المنشأة) يغيّره المالك من ملفه الشخصي بكلمة مروره فقط
        if (user.Role == UserRole.Owner && user.Id != _current.UserId && !string.IsNullOrWhiteSpace(r.Email)
            && !string.Equals(r.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
            throw new ConflictException(Messages.OwnerEmailFromProfileOnly);
        await ApplyEmailAsync(user, r.Email, employeeId, ct);

        user.Name = r.Name.Trim(); user.Phone = r.Phone; user.Role = role?.BaseRole ?? r.Role; user.CustomRoleId = role?.Id;
        user.JobTitle = r.JobTitle; user.Department = r.Department; user.IsActive = r.IsActive;
        // المالك يعمل في كل المواقع دائماً
        user.AllowedWarehouseIds = user.Role == UserRole.Owner ? null : await SitesCsvAsync(r.AllowedWarehouseIds, ct);
        user.AvatarInitials = AuthService.Initials(user.Name);
        await _db.SaveChangesAsync(ct);
        return ToDto(user, employeeId);
    }

    private static UserDto ToDto(User user, Guid? employeeId = null)
    {
        var dto = Mapper.Map<UserDto>(user);
        dto.AllowedWarehouseIds = WarehouseSessionService.ParseIds(user.AllowedWarehouseIds) ?? new List<Guid>();
        dto.EmployeeId = employeeId;
        return dto;
    }

    /// <summary>قائمة المواقع المسموحة للحفظ (فارغة = كل المواقع)؛ كل موقع يجب أن يكون موقعاً في المنشأة.</summary>
    private async Task<string?> SitesCsvAsync(List<Guid>? ids, CancellationToken ct)
    {
        var list = (ids ?? new List<Guid>()).Where(g => g != Guid.Empty).Distinct().ToList();
        if (list.Count == 0) return null;
        if (await _db.Set<Warehouse>().CountAsync(w => list.Contains(w.Id), ct) != list.Count)
            throw new ValidationFailedException(Messages.WarehouseNotFound);
        return string.Join(',', list);
    }

    /// <summary>الدور المخصّص المسند (null = الدور الأساسي وحده). الدور المعطّل لا يُسند إلا لمن عليه أصلاً.</summary>
    private async Task<RoleDefinition?> ResolveCustomRoleAsync(Guid? id, CancellationToken ct, Guid? keepFor = null)
    {
        if (id == null) return null;
        var role = await _db.Set<RoleDefinition>().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && !r.IsSystem, ct)
            ?? throw new ValidationFailedException(Messages.RoleNotFound);
        if (!role.IsActive && role.Id != keepFor) throw new ConflictException(Messages.RoleDisabledCannotAssign);
        return role;
    }

    public async Task<UserDto> UpdateProfileAsync(UpdateProfileDto r, CancellationToken ct = default)
    {
        var id = _current.UserId ?? throw new UnauthorizedAppException();
        var user = await _db.Set<User>().FirstAsync(u => u.Id == id, ct);
        var employeeId = await EmployeeOfAsync(user.Id, ct);
        EnsureNameNotManagedByHr(user, employeeId, r.Name);
        if (!string.IsNullOrWhiteSpace(r.Name)) { user.Name = r.Name.Trim(); user.AvatarInitials = AuthService.Initials(user.Name); }
        if (r.Phone != null) user.Phone = r.Phone;
        if (r.AvatarUrl != null) user.AvatarUrl = r.AvatarUrl;
        if (r.JobTitle != null) user.JobTitle = r.JobTitle;
        if (r.Department != null) user.Department = r.Department;
        // تغيير بريد الدخول من الملف الشخصي يتطلب كلمة المرور الحالية
        if (!string.IsNullOrWhiteSpace(r.Email) && !string.Equals(r.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase)
            && (user.PasswordHash == null || string.IsNullOrEmpty(r.CurrentPassword)
                || _hasher.VerifyHashedPassword(user, user.PasswordHash, r.CurrentPassword) == PasswordVerificationResult.Failed))
            throw new ValidationFailedException(Messages.CurrentPasswordIncorrect);
        await ApplyEmailAsync(user, r.Email, employeeId, ct);
        await _db.SaveChangesAsync(ct);
        return ToDto(user, employeeId);
    }

    public async Task<OperationResultDto> ChangePasswordAsync(ChangePasswordRequestDto r, CancellationToken ct = default)
    {
        var id = _current.UserId ?? throw new UnauthorizedAppException();
        var user = await _db.Set<User>().FirstAsync(u => u.Id == id, ct);
        if (user.PasswordHash == null || string.IsNullOrEmpty(r.CurrentPassword)
            || _hasher.VerifyHashedPassword(user, user.PasswordHash, r.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new ValidationFailedException(Messages.CurrentPasswordIncorrect);
        var next = r.NewPassword?.Trim() ?? string.Empty;
        if (next.Length < 8) throw new ValidationFailedException(Messages.NewPasswordMin8);
        if (next == r.CurrentPassword) throw new ValidationFailedException(Messages.NewPasswordMustDiffer);
        user.PasswordHash = _hasher.HashPassword(user, next);
        await _db.SaveChangesAsync(ct);
        return new OperationResultDto { Message = "تم تغيير كلمة المرور بنجاح." };
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        if (id == _current.UserId) throw new ConflictException(Messages.CannotDeactivateSelf);
        var user = await _db.Set<User>().FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException(Messages.UserNotFound);
        if (user.Role == UserRole.Owner) throw new ConflictException(Messages.CannotDeactivateOwner);
        user.IsActive = false;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _db.Set<User>().FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException(Messages.UserNotFound);
        if (user.IsActive) return;
        var sub = await _db.Set<Subscription>().OrderByDescending(s => s.StartDate).FirstOrDefaultAsync(ct);
        if (user.Role != UserRole.Employee && sub != null
            && await _db.Set<User>().CountAsync(u => u.IsActive && u.Role != UserRole.Employee, ct) >= sub.MaxUsers)
            throw new ConflictException(Messages.UserLimitReached);
        user.IsActive = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(Guid id, string password, CancellationToken ct = default)
    {
        if (password is null || password.Length < 8) throw new ValidationFailedException(Messages.PasswordMin8);
        var user = await _db.Set<User>().FirstOrDefaultAsync(u => u.Id == id, ct) ?? throw new NotFoundException(Messages.UserNotFound);
        if (user.Role == UserRole.Owner && user.Id != _current.UserId) throw new ConflictException(Messages.CannotDeactivateOwner);
        user.PasswordHash = _hasher.HashPassword(user, password);
        await _db.SaveChangesAsync(ct);
    }
}
