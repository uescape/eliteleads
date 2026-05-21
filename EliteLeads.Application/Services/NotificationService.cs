using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class NotificationService : INotificationService
{
    private readonly EliteLeadsDbContext _context;

    public NotificationService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(long userId, long agencyId, string type, string title, string message,
                                  string? entityType = null, long? entityId = null)
    {
        var notification = new Notification
        {
            UserId     = userId,
            AgencyId   = agencyId,
            Type       = type,
            Title      = title,
            Message    = message,
            EntityType = entityType,
            EntityId   = entityId,
            IsRead     = false,
            CreatedAt  = DateTime.UtcNow
        };
        _context.Notifications.Add(notification);
        await _context.SaveChangesAsync();
    }

    public async Task<ApiResponse<int>> GetUnreadCountAsync(long userId)
    {
        var count = await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .CountAsync();
        return ApiResponse<int>.Ok(count);
    }

    public async Task<ApiResponse<PagedResultDto<NotificationResponseDto>>> GetNotificationsAsync(
        long userId, int page, int pageSize)
    {
        var query = _context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationResponseDto
            {
                NotificationId = n.NotificationId,
                Type           = n.Type,
                Title          = n.Title,
                Message        = n.Message,
                EntityType     = n.EntityType,
                EntityId       = n.EntityId,
                IsRead         = n.IsRead,
                CreatedAt      = n.CreatedAt
            })
            .ToListAsync();

        return ApiResponse<PagedResultDto<NotificationResponseDto>>.Ok(new PagedResultDto<NotificationResponseDto>
        {
            Items      = items,
            TotalCount = total,
            Page       = page,
            PageSize   = pageSize
        });
    }

    public async Task<ApiResponse<bool>> MarkAsReadAsync(long notificationId, long userId)
    {
        var n = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);
        if (n == null) return ApiResponse<bool>.Fail("Notification not found");
        n.IsRead = true;
        await _context.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> MarkAllAsReadAsync(long userId)
    {
        await _context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return ApiResponse<bool>.Ok(true, "All notifications marked as read");
    }

    public async Task DeleteOlderThanAsync(DateTime cutoff)
    {
        await _context.Notifications
            .Where(n => n.CreatedAt < cutoff)
            .ExecuteDeleteAsync();
    }
}
