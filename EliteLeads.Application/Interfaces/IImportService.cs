using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for handling CSV import operations and import history management.
/// Supports column mapping via saved profiles, retry logic, and detailed import tracking.
/// </summary>
public interface IImportService
{
    /// <summary>
    /// Retrieves the import history for the specified user with pagination.
    /// </summary>
    /// <param name="userId">User ID to filter imports</param>
    /// <param name="page">Page number (1-based)</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <returns>Paged result containing import log entries</returns>
    Task<PagedResult<ImportLogDto>> GetImportHistoryAsync(long userId, int page, int pageSize);

    /// <summary>
    /// Imports leads from a CSV file with optional column mapping.
    /// </summary>
    /// <param name="userId">User ID performing the import</param>
    /// <param name="file">CSV file to import</param>
    /// <param name="columnMapId">Optional SourceMapping ID for column mapping (CsvProfile type)</param>
    /// <returns>Import result with summary and import ID</returns>
    /// <exception cref="ArgumentException">Thrown if file is invalid or parsing fails</exception>
    Task<ImportResultDto> ImportCsvAsync(long userId, IFormFile file, long? columnMapId);

    /// <summary>
    /// Retries a previously failed import using the original file.
    /// </summary>
    /// <param name="userId">User ID performing the retry</param>
    /// <param name="importId">ID of the ImportLog entry to retry</param>
    /// <returns>Import result with updated summary</returns>
    /// <exception cref="KeyNotFoundException">Thrown if import not found</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown if user doesn't own the import</exception>
    Task<ImportResultDto> RetryImportAsync(long userId, long importId);
}
