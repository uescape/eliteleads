// EliteLeads.Application/Services/PermissionService.cs
using EliteLeads.Application.Interfaces;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EliteLeads.Domain.Entities;

namespace EliteLeads.Application.Services;

public class PermissionService : IPermissionService
{
    private readonly EliteLeadsDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PermissionService(EliteLeadsDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IReadOnlySet<string>> GetUserPermissionsAsync(long userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null) return new HashSet<string>();

        var roleNames = await _userManager.GetRolesAsync(user);
        // Collect role permissions in a single query (role ID lookup as subquery)
        var rolePerms = await _context.RolePermissions
            .Where(rp => _context.Roles
                .Where(r => roleNames.Contains(r.Name!))
                .Select(r => r.Id)
                .Contains(rp.RoleId))
            .Select(rp => rp.Permission)
            .Distinct()
            .ToListAsync();

        var permSet = new HashSet<string>(rolePerms);

        // Apply user overrides
        var userOverrides = await _context.UserPermissions
            .Where(up => up.UserId == userId)
            .ToListAsync();

        foreach (var o in userOverrides)
        {
            if (o.IsGranted) permSet.Add(o.Permission);
            else permSet.Remove(o.Permission);
        }

        return permSet;
    }

    public async Task<bool> HasPermissionAsync(long userId, string permission)
    {
        var perms = await GetUserPermissionsAsync(userId);
        return perms.Contains(permission);
    }
}
