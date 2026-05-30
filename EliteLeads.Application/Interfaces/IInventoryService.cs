using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface IInventoryService
{
    /// <summary>
    /// Returns a paginated unified intake log for the caller's agency.
    /// Sources: LeadAcquisition (Acquired), ImportLog (Imported), Lead manual adds (Added).
    /// Optionally filtered by type ("Acquired" | "Imported" | "Added") and free-text search.
    /// </summary>
    Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId);

    Task<ApiResponse<LeadMapDataDto>> GetMapDataAsync(long userId);
}
