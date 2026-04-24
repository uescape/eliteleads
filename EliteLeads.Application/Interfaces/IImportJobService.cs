using EliteLeads.Application.DTOs;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Manages the lifecycle of asynchronous import jobs.
/// Background processing is triggered via Hangfire through
/// <see cref="IBackgroundJobService"/>.
/// </summary>
public interface IImportJobService
{
    /// <summary>
    /// Creates a new ImportJob record and returns its ID.
    /// Called before enqueueing the Hangfire job.
    /// </summary>
    /// <param name="fileName">Original upload file name.</param>
    /// <param name="filePath">Temporary file path used by the background processor.</param>
    /// <param name="totalRows">Row count determined during preview/parse.</param>
    /// <param name="userId">ID of the user who initiated the upload.</param>
    /// <param name="agencyId">Optional agency scope.</param>
    Task<long> CreateImportJobAsync(string fileName, string filePath, int totalRows, long userId, long? agencyId);

    /// <summary>
    /// Background method called by Hangfire.  Reads the CSV from disk,
    /// imports rows in batches of 100, and updates progress after each batch.
    /// </summary>
    /// <param name="jobId">ImportJob primary key.</param>
    Task ProcessImportJobAsync(long jobId);

    /// <summary>
    /// Returns the current status and progress of an import job.
    /// Enforces multi-tenant ownership — throws <see cref="UnauthorizedAccessException"/>
    /// when the job does not belong to <paramref name="userId"/>.
    /// </summary>
    Task<ImportJobDto?> GetImportJobStatusAsync(long jobId, long userId, long? agencyId);

    /// <summary>
    /// Marks the job as Cancelled if it is still in Queued or Running state.
    /// </summary>
    Task<bool> CancelImportJobAsync(long jobId, long userId, long? agencyId);

    /// <summary>
    /// Returns a paged list of import jobs for the calling user/agency.
    /// </summary>
    Task<(List<ImportJobDto> Items, int TotalCount)> GetImportJobsAsync(
        long userId, long? agencyId, int page = 1, int pageSize = 20);
}
