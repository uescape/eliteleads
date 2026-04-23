using EliteLeads.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Service for managing CSV imports and import history.
/// Handles CSV parsing, column mapping, and lead creation from imported data.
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
    /// Imports a CSV file and creates leads from the data.
    /// Applies optional column mapping profile if provided.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who is performing the import</param>
    /// <param name="file">The CSV file to import</param>
    /// <param name="columnMapId">Optional ID of a saved column mapping profile</param>
    /// <returns>ImportResultDto with totals and result details</returns>
    Task<ImportResultDto> ImportCsvAsync(long? agencyId, long userId, IFormFile file, long? columnMapId = null);

    /// <summary>
    /// Retries a previously failed or partial import.
    /// </summary>
    /// <param name="agencyId">Optional agency ID for multi-tenancy</param>
    /// <param name="userId">User ID who owns the import</param>
    /// <param name="importId">The import ID to retry</param>
    /// <returns>ImportResultDto with retry results</returns>
    Task<ImportResultDto> RetryImportAsync(long? agencyId, long userId, long importId);
}
