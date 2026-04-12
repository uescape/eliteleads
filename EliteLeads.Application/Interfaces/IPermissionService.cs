// EliteLeads.Application/Interfaces/IPermissionService.cs
namespace EliteLeads.Application.Interfaces;

public interface IPermissionService
{
    Task<IReadOnlySet<string>> GetUserPermissionsAsync(long userId);
    Task<bool> HasPermissionAsync(long userId, string permission);
}
