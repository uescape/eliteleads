namespace EliteLeads.Application.Interfaces;

/// <summary>
/// Records audit entries for every request authenticated via an API key.
/// Implementations must be safe to call in a fire-and-forget fashion — errors
/// should be swallowed and logged rather than bubbled up to the caller.
/// </summary>
public interface IApiKeyAuditService
{
    /// <summary>
    /// Persists an audit record for a completed API key–authenticated request.
    /// </summary>
    /// <param name="apiKeyId">ID of the API key that authenticated the request.</param>
    /// <param name="endpoint">Route/path that was invoked (e.g. "POST /api/inbound/leads").</param>
    /// <param name="statusCode">HTTP status code that was returned to the caller.</param>
    /// <param name="responseTimeMs">Total elapsed time in milliseconds.</param>
    /// <param name="ipAddress">Originating IP address of the request (may be null if unavailable).</param>
    Task RecordAsync(
        long apiKeyId,
        string endpoint,
        int statusCode,
        int responseTimeMs,
        string? ipAddress);
}
