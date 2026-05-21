using EliteLeads.Application.Interfaces;

namespace EliteLeads.API.BackgroundServices.Jobs;

public class NotificationCleanupJob
{
    private readonly INotificationService _notificationService;

    public NotificationCleanupJob(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public async Task RunAsync()
    {
        var cutoff = DateTime.UtcNow.AddDays(-90);
        await _notificationService.DeleteOlderThanAsync(cutoff);
    }
}
