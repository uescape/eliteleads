using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing CSV imports and import history.
/// Handles CSV parsing, column mapping, and lead creation from imported data.
/// Files with fewer than 1 000 rows are processed synchronously.
/// Larger files are staged to disk and processed by a Hangfire background job.
/// </summary>
public interface IImportService
{
    /// <summary>
    /// Retrieves the import history for a user/agency with pagination.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID filter</param>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Number of records per page</param>
    /// <returns>Paged list of ImportLogDto</returns>
    Task<(List<ImportLogDto> Items, int TotalCount)> GetImportHistoryAsync(long? agencyId, long userId, int page = 1, int pageSize = 20);

    /// <summary>
    /// Parses the first 10 rows of a CSV file, validates each row, and checks
    /// for potential duplicates — without creating any leads.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID performing the preview</param>
    /// <param name="file">The CSV file to preview</param>
    /// <returns>
    /// CsvPreviewDto containing sample rows with validation results, duplicate
    /// counts, and an estimated import duration.
    /// </returns>
    Task<CsvPreviewDto> PreviewCsvAsync(long? agencyId, long userId, IFormFile file);

    /// <summary>
    /// Imports a CSV file and creates leads from the data.
    /// Files with fewer than 1 000 rows are handled synchronously and return a
    /// completed <see cref="ImportResultDto"/>.
    /// Larger files are written to a temporary path and an
    /// <see cref="AsyncImportAcceptedDto"/> is returned instead — callers must
    /// poll <c>GET /api/import/jobs/{id}</c> for progress.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who is performing the import</param>
    /// <param name="file">The CSV file to import</param>
    /// <param name="columnMapId">Optional ID of a saved column mapping profile</param>
    /// <returns>
    /// ImportResultDto (sync, small files) or AsyncImportAcceptedDto (async, large files).
    /// The concrete runtime type is always one of these two; callers should check
    /// <c>result is AsyncImportAcceptedDto</c> to branch on async behaviour.
    /// </returns>
    Task<object> ImportCsvAsync(long? agencyId, long userId, IFormFile file, long? columnMapId = null);

    /// <summary>
    /// Core import routine used both by the synchronous path and by the
    /// Hangfire background job.  Imports rows from the supplied CSV stream and
    /// optionally updates an ImportJob record for progress tracking.
    /// </summary>
    /// <param name="agencyId">Optional agency scope.</param>
    /// <param name="userId">User ID who owns the import.</param>
    /// <param name="csvStream">Open, readable stream positioned at the start of the CSV.</param>
    /// <param name="fileName">Original file name (used for logging).</param>
    /// <param name="jobId">
    /// When non-null the method updates ImportJob.ProcessedRows after every 100
    /// rows so the caller can poll for progress.
    /// </param>
    /// <returns>ImportResultDto with final totals.</returns>
    Task<ImportResultDto> ImportCsvFromStreamAsync(
        long? agencyId,
        long userId,
        Stream csvStream,
        string fileName,
        long? jobId = null);

    /// <summary>
    /// Retries a previously failed or partial import.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns the import</param>
    /// <param name="importId">The import ID to retry</param>
    /// <returns>ImportResultDto with retry results</returns>
    Task<ImportResultDto> RetryImportAsync(long? agencyId, long userId, long importId);
}
