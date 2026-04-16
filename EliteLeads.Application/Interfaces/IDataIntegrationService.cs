using EliteLeads.Application.DTOs;

namespace EliteLeads.Application.Interfaces;

public interface IDataIntegrationService
{
    /// <summary>
    /// Intelligently maps CSV column headers to EliteLeads Lead schema fields using Claude API.
    /// </summary>
    /// <param name="request">CSV mapping request containing column headers</param>
    /// <param name="userId">The user performing the mapping operation</param>
    /// <param name="agencyId">Optional agency ID for multi-tenant scenarios</param>
    /// <returns>CSV mapping response with mapped fields and token usage info</returns>
    Task<CsvMappingResponseDto> MapCsvHeadersAsync(
        CsvMappingRequestDto request,
        long userId,
        long? agencyId);
}
