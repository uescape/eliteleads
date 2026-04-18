using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Facade service for Data Integration Phase F.
/// Wraps Phase F.1-F.2 services (ApiKey, Credential, Webhook, SourceMapping)
/// and provides new API Connector methods for Phase F.3.
/// All methods resolve agencyId server-side and validate user access.
/// </summary>
public interface IDataIntegrationService
{
    // ============ API KEY METHODS ============

    /// <summary>
    /// Retrieves all API keys for the authenticated user.
    /// Resolves agencyId server-side.
    /// </summary>
    Task<List<ApiKeyResponseDto>> GetApiKeysAsync(long userId);

    /// <summary>
    /// Creates a new API key for the authenticated user.
    /// Resolves agencyId server-side. Returns both the full key (shown once) and masked response.
    /// </summary>
    Task<ApiKeyCreatedDto> CreateApiKeyAsync(long userId, string keyName);

    /// <summary>
    /// Revokes an API key, soft-deleting it.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task RevokeApiKeyAsync(long userId, long keyId);

    // ============ OUTBOUND CREDENTIAL METHODS ============

    /// <summary>
    /// Retrieves all outbound credentials for the authenticated user.
    /// Resolves agencyId server-side. Returns masked values only.
    /// </summary>
    Task<List<OutboundCredentialDto>> GetOutboundCredentialsAsync(long userId);

    /// <summary>
    /// Creates or updates an outbound credential.
    /// Resolves agencyId server-side. Encrypts the credential value.
    /// </summary>
    Task<OutboundCredentialDto> UpsertOutboundCredentialAsync(long userId, UpsertCredentialDto dto);

    /// <summary>
    /// Deletes an outbound credential.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task DeleteOutboundCredentialAsync(long userId, long credentialId);

    // ============ WEBHOOK CONFIG METHODS ============

    /// <summary>
    /// Retrieves all webhook configurations for the authenticated user.
    /// Resolves agencyId server-side.
    /// </summary>
    Task<List<WebhookConfigDto>> GetWebhookConfigsAsync(long userId);

    /// <summary>
    /// Creates or updates a webhook configuration.
    /// Resolves agencyId server-side.
    /// </summary>
    Task<WebhookConfigDto> UpsertWebhookConfigAsync(long userId, UpsertWebhookDto dto);

    /// <summary>
    /// Deletes a webhook configuration.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task DeleteWebhookConfigAsync(long userId, long webhookId);

    /// <summary>
    /// Tests a webhook by sending a sample payload.
    /// Resolves agencyId server-side. Returns test result with status code and response.
    /// </summary>
    Task TestWebhookAsync(long userId, long webhookId);

    // ============ WEBHOOK LOG METHODS ============

    /// <summary>
    /// Retrieves webhook activity logs with optional filtering.
    /// Resolves agencyId server-side. Supports pagination.
    /// </summary>
    Task<PagedResult<WebhookLogDto>> GetWebhookLogsAsync(long userId, string? direction, int page, int pageSize);

    // ============ SOURCE MAPPING METHODS ============

    /// <summary>
    /// Retrieves all source mappings (CSV profiles, source tags) for the authenticated user.
    /// Resolves agencyId server-side. Optional filter by mapping type.
    /// </summary>
    Task<List<SourceMappingDto>> GetSourceMappingsAsync(long userId, string? mappingType);

    /// <summary>
    /// Creates or updates a source mapping.
    /// Resolves agencyId server-side.
    /// </summary>
    Task<SourceMappingDto> UpsertSourceMappingAsync(long userId, UpsertSourceMappingDto dto);

    /// <summary>
    /// Deletes a source mapping.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task DeleteSourceMappingAsync(long userId, long mappingId);

    // ============ API CONNECTOR METHODS (NEW) ============

    /// <summary>
    /// Retrieves all API connectors for the authenticated user.
    /// Resolves agencyId server-side.
    /// </summary>
    Task<List<ApiConnectorDto>> GetApiConnectorsAsync(long userId);

    /// <summary>
    /// Creates a new API connector.
    /// Resolves agencyId server-side. Encrypts credentials if provided.
    /// </summary>
    Task<ApiConnectorDto> CreateApiConnectorAsync(long userId, UpsertApiConnectorDto dto);

    /// <summary>
    /// Updates an existing API connector.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task<ApiConnectorDto> UpdateApiConnectorAsync(long userId, long connectorId, UpsertApiConnectorDto dto);

    /// <summary>
    /// Deletes an API connector.
    /// Resolves agencyId server-side. Validates ownership.
    /// </summary>
    Task DeleteApiConnectorAsync(long userId, long connectorId);

    /// <summary>
    /// Tests an API connector by making a sample HTTP request.
    /// Does NOT require connector to be saved. Returns first 10 rows of parsed response.
    /// </summary>
    Task<ApiConnectorTestResponseDto> TestApiConnectorAsync(long userId, UpsertApiConnectorDto dto);

    /// <summary>
    /// Retrieves field mapping configuration for a connector.
    /// Maps API response fields to Lead entity fields.
    /// </summary>
    Task<ApiConnectorMappingDto?> GetApiMappingAsync(long userId, long connectorId);

    /// <summary>
    /// Saves or updates field mapping for a connector.
    /// </summary>
    Task<ApiConnectorMappingDto> SaveApiMappingAsync(long userId, long connectorId, UpsertApiConnectorMappingDto dto);

    /// <summary>
    /// Fetches data from a connector and returns preview (up to 50 rows).
    /// Applies field mapping to transform API response to Lead format.
    /// </summary>
    Task<FetchPreviewDto> FetchFromConnectorAsync(long userId, long connectorId);

    /// <summary>
    /// Saves fetched lead data from a connector to the database.
    /// Validates rate limits in controller. Increments agency lead count.
    /// </summary>
    Task<ImportResultDto> SaveFetchedDataAsync(long userId, long connectorId, List<TransformedLeadDto> leads);
}
