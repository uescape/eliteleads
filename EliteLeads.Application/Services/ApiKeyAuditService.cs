using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Writes <see cref="ApiKeyAudit"/> records to the database.
/// Errors are logged and swallowed so audit failures never break the caller.
/// </summary>
public class ApiKeyAuditService : IApiKeyAuditService
{
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<ApiKeyAuditService> _logger;

    public ApiKeyAuditService(EliteLeadsDbContext context, ILogger<ApiKeyAuditService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task RecordAsync(
        long apiKeyId,
        string endpoint,
        int statusCode,
        int responseTimeMs,
        string? ipAddress)
    {
        try
        {
            var audit = new ApiKeyAudit
            {
                ApiKeyId = apiKeyId,
                RequestTimestamp = DateTime.UtcNow,
                Endpoint = endpoint,
                StatusCode = statusCode,
                ResponseTimeMs = responseTimeMs,
                IpAddress = ipAddress
            };

            _context.ApiKeyAudits.Add(audit);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Audit failure must never crash the request — log and continue.
            _logger.LogError(
                ex,
                "Failed to write API key audit record. ApiKeyId={ApiKeyId} Endpoint={Endpoint}",
                apiKeyId, endpoint);
        }
    }
}
