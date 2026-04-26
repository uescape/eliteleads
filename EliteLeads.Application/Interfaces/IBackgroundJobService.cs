namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Thin façade over Hangfire for enqueueing fire-and-forget background jobs.
/// Keeping Hangfire references out of the Application layer preserves the
/// clean-architecture boundary — only the API/Infrastructure layer depends on
/// the Hangfire package.
/// </summary>
public interface IBackgroundJobService
{
    /// <summary>
    /// Enqueues an import job for background processing via Hangfire.
    /// </summary>
    /// <param name="jobId">ImportJob primary key to process.</param>
    void EnqueueImport(long jobId);

    /// <summary>
    /// Enqueues a single pass of the webhook event processor via Hangfire.
    /// </summary>
    void EnqueueWebhookProcessing();
}
