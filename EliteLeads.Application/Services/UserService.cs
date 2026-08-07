using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly EliteLeadsDbContext _context;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        EliteLeadsDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
    }

    public async Task<ApiResponse<List<UserResponseDto>>> GetAllUsersAsync(long? agencyId = null)
    {
        var query = _userManager.Users.AsNoTracking().AsQueryable();

        if (agencyId.HasValue && agencyId > 0)
            query = query.Where(u => u.AgencyId == agencyId);

        var users = await query.ToListAsync();
        if (users.Count == 0)
            return ApiResponse<List<UserResponseDto>>.Ok([]);

        var userIds = users.Select(u => u.Id).ToList();

        // Single query for all roles across all users (replaces N per-user GetRolesAsync calls)
        var rolesByUserId = await _context.UserRoles
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .GroupBy(x => x.UserId)
            .ToDictionaryAsync(g => g.Key, g => (IList<string>)g.Select(x => x.Name).ToList());

        // Single query for all agency names
        var agencyIds = users.Where(u => u.AgencyId.HasValue).Select(u => u.AgencyId!.Value).Distinct().ToList();
        var agencyNames = agencyIds.Count > 0
            ? await _context.Agencies.AsNoTracking()
                .Where(a => agencyIds.Contains(a.AgencyId))
                .ToDictionaryAsync(a => a.AgencyId, a => a.AgencyName)
            : new Dictionary<long, string>();

        var result = users.Select(user =>
        {
            rolesByUserId.TryGetValue(user.Id, out var roles);
            var dto = MapToDto(user, roles ?? []);
            if (user.AgencyId.HasValue && agencyNames.TryGetValue(user.AgencyId.Value, out var name))
                dto.AgencyName = name;
            return dto;
        }).ToList();

        return ApiResponse<List<UserResponseDto>>.Ok(result);
    }

    public async Task<ApiResponse<UserResponseDto>> GetUserByIdAsync(long id, long callerUserId, long? callerAgencyId, bool callerIsSuperAdmin)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse<UserResponseDto>.Fail("User not found.");

        // Intentional asymmetry vs. LeadService's CallerCanAccess (which has no SuperAdmin
        // bypass): this mirrors the existing GetAllUsersAsync precedent and reflects a real
        // SuperAdmin admin-UI need to look up users across agencies. Leads have no equivalent
        // cross-agency SuperAdmin use case, so don't "fix" this by adding one there or removing
        // it here without re-checking both call sites.
        var isAuthorized = callerIsSuperAdmin
            || (callerAgencyId.HasValue && user.AgencyId == callerAgencyId.Value)
            || (!callerAgencyId.HasValue && user.Id == callerUserId);

        if (!isAuthorized)
            return ApiResponse<UserResponseDto>.Fail("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles));
    }

    public async Task<ApiResponse<UserResponseDto>> CreateUserAsync(CreateUserDto dto)
    {
        var existing = await _userManager.FindByEmailAsync(dto.Email);
        if (existing != null)
            return ApiResponse<UserResponseDto>.Fail("Email is already in use.");

        // Enforce seat limits when adding a member to an agency
        if (dto.AgencyId.HasValue)
        {
            var agency = await _context.Agencies
                .Include(a => a.SubscriptionPlan)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.AgencyId == dto.AgencyId.Value);

            var maxUsers = agency?.SubscriptionPlan?.MaxUsers ?? agency?.MaxUsers ?? -1;
            if (maxUsers != -1)
            {
                var currentCount = await _context.Users
                    .CountAsync(u => u.AgencyId == dto.AgencyId.Value && u.IsActive == true);
                if (currentCount >= maxUsers)
                    return ApiResponse<UserResponseDto>.Fail(
                        $"Seat limit reached. Your plan allows {maxUsers} user(s). Upgrade to add more members.");
            }
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email.Split('@')[0],
            Email = dto.Email,
            FullName = dto.FullName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow,
            AgencyId = dto.AgencyId
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<UserResponseDto>.Fail("Failed to create user.", errors);
        }

        if (await _roleManager.RoleExistsAsync(dto.Role))
            await _userManager.AddToRoleAsync(user, dto.Role);

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles), "User created successfully.");
    }

    public async Task<ApiResponse<UserResponseDto>> UpdateUserAsync(long id, UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse<UserResponseDto>.Fail("User not found.");

        if (dto.FullName != null)
            user.FullName = dto.FullName;

        if (dto.Email != null && dto.Email != user.Email)
        {
            var emailTaken = await _userManager.FindByEmailAsync(dto.Email);
            if (emailTaken != null && emailTaken.Id != id)
                return ApiResponse<UserResponseDto>.Fail("Email is already in use.");

            user.Email = dto.Email;
            user.NormalizedEmail = dto.Email.ToUpperInvariant();
        }

        if (dto.IsActive.HasValue)
            user.IsActive = dto.IsActive.Value;

        user.UpdatedAt = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse<UserResponseDto>.Fail("Failed to update user.", errors);
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ApiResponse<UserResponseDto>.Ok(MapToDto(user, roles), "User updated successfully.");
    }

    public async Task<ApiResponse> DeleteUserAsync(long id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        // Soft delete
        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return ApiResponse.Ok("User deactivated successfully.");
    }

    public async Task<ApiResponse> AssignRoleAsync(long userId, AssignRoleDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        if (!await _roleManager.RoleExistsAsync(dto.Role))
            return ApiResponse.Fail($"Role '{dto.Role}' does not exist.");

        if (await _userManager.IsInRoleAsync(user, dto.Role))
            return ApiResponse.Fail($"User already has role '{dto.Role}'.");

        await _userManager.AddToRoleAsync(user, dto.Role);
        return ApiResponse.Ok($"Role '{dto.Role}' assigned successfully.");
    }

    public async Task<ApiResponse> RemoveRoleAsync(long userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        if (!await _userManager.IsInRoleAsync(user, role))
            return ApiResponse.Fail($"User does not have role '{role}'.");

        await _userManager.RemoveFromRoleAsync(user, role);
        return ApiResponse.Ok($"Role '{role}' removed successfully.");
    }

    public async Task<ApiResponse> ChangePasswordAsync(long userId, ChangePasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(e => e.Description).ToList();
            return ApiResponse.Fail("Failed to change password.", errors);
        }

        return ApiResponse.Ok("Password changed successfully.");
    }

    public async Task<ApiResponse<List<string>>> GetAvailableRolesAsync()
    {
        var roles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        return ApiResponse<List<string>>.Ok(roles);
    }

    public async Task<ApiResponse> UpdateThemePreferencesAsync(long userId, string? themePreferences)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
            return ApiResponse.Fail("User not found.");

        user.ThemePreferences = themePreferences;
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        return ApiResponse.Ok("Preferences updated.");
    }

    private static UserResponseDto MapToDto(ApplicationUser user, IList<string> roles)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName ?? string.Empty,
            UserName = user.UserName,
            IsActive = user.IsActive ?? true,
            LastLogin = user.LastLogin,
            CreatedAt = user.CreatedAt,
            Roles = roles.ToList(),
            AgencyId = user.AgencyId,
            ThemePreferences = user.ThemePreferences
        };
    }
}
