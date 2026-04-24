using EliteLeads.Application.DTOs;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Facade interface for Data Integration operations.
/// Note: Phase G services provide specific implementations.
/// This interface maintained for backward compatibility with existing controller.
/// </summary>
public interface IDataIntegrationService
{
    // API Connector methods
    Task<object> GetApiConnectorsAsync(long userId);
    Task<object> CreateApiConnectorAsync(long userId, object dto);
    Task<object> UpdateApiConnectorAsync(long userId, long id, object dto);
    Task DeleteApiConnectorAsync(long userId, long id);
    Task<object> TestApiConnectorAsync(long userId, object dto);
    Task<object> GetApiMappingAsync(long userId, long connectorId);
    Task<object> SaveApiMappingAsync(long userId, long connectorId, object mapping);
    Task<object> FetchFromConnectorAsync(long userId, long connectorId);
    Task<object> SaveFetchedDataAsync(long userId, long connectorId, object data);
}
