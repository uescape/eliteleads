using EliteLeads.Application.DTOs;

namespace EliteLeads.Application.Interfaces;

public interface IDataIntegrationService
{
    // API Connector operations
    Task<List<ApiConnectorDto>> GetApiConnectorsAsync(long userId);
    Task<ApiConnectorDto> CreateApiConnectorAsync(long userId, UpsertApiConnectorDto dto);
    Task<ApiConnectorDto> UpdateApiConnectorAsync(long userId, long id, UpsertApiConnectorDto dto);
    Task DeleteApiConnectorAsync(long userId, long id);
    Task<ApiConnectorTestResponseDto> TestApiConnectorAsync(long userId, UpsertApiConnectorDto dto);

    // API Mapping operations
    Task<ApiConnectorMappingDto> GetApiMappingAsync(long userId, long connectorId);
    Task<ApiConnectorMappingDto> SaveApiMappingAsync(long userId, long connectorId, UpsertApiConnectorMappingDto dto);

    // Fetch operations
    Task<FetchPreviewDto> FetchFromConnectorAsync(long userId, long connectorId);
    Task<ImportResultDto> SaveFetchedDataAsync(long userId, long connectorId, List<TransformedLeadDto> rows);
}
