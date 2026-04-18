namespace EliteLeads.Application.Services;

using EliteLeads.Application.DTOs;

public interface IApiRateLimitService
{
    Task<(bool CanFetch, string Message)> CanFetchAsync(long? agencyId, long connectorId);
    Task IncrementFetchCountAsync(long? agencyId, long connectorId, long userId, int recordCount);
    Task<FetchQuotaDto> GetRemainingQuotaAsync(long? agencyId, long connectorId);
    Task<PagedResult<FetchLogDto>> GetFetchHistoryAsync(long? agencyId, int page, int pageSize);
}
