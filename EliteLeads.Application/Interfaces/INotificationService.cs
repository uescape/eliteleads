using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface INotificationService
{
    Task CreateAsync(long userId, long agencyId, string type, string title, string message,
                     string? entityType = null, long? entityId = null);
    Task<ApiResponse<int>> GetUnreadCountAsync(long userId);
    Task<ApiResponse<PagedResultDto<NotificationResponseDto>>> GetNotificationsAsync(long userId, int page, int pageSize);
    Task<ApiResponse<bool>> MarkAsReadAsync(long notificationId, long userId);
    Task<ApiResponse<bool>> MarkAllAsReadAsync(long userId);
    Task DeleteOlderThanAsync(DateTime cutoff);
}
