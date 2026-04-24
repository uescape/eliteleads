using EliteLeads.Application.Interfaces;
using Hangfire;
using Microsoft.Extensions.Logging;

namespace EliteLeads.API.BackgroundServices;

/// <summary>
/// Hangfire-backed implementation of <see cref="IBackgroundJobService"/>.
/// Lives in the API project so it can reference both the Application interfaces
/// and the Hangfire package without creating a circular dependency.
/// </summary>
public class HangfireBackgroundJobService : IBackgroundJobService
{
    private readonly IBackgroundJobClient _jobClient;
    private readonly ILogger<HangfireBackgroundJobService> _logger;

    public HangfireBackgroundJobService(
        IBackgroundJobClient jobClient,
        ILogger<HangfireBackgroundJobService> logger)
    {
        _jobClient = jobClient ?? throw new ArgumentNullException(nameof(jobClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public void EnqueueImport(long jobId)
    {
        // Hangfire serialises jobId and calls ProcessImportJobAsync on a worker
        // thread using the DI container registered in Program.cs.
        _jobClient.Enqueue<IImportJobService>(svc => svc.ProcessImportJobAsync(jobId));
        _logger.LogInformation("Enqueued Hangfire import job for ImportJobId={JobId}", jobId);
    }

    /// <inheritdoc/>
    public void EnqueueWebhookProcessing()
    {
        _jobClient.Enqueue<IWebhookEventService>(svc => svc.ProcessPendingEventsAsync(50));
        _logger.LogInformation("Enqueued Hangfire webhook-processing job.");
    }
}
