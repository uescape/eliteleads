namespace EliteLeads.Domain.Entities;

/// <summary>
/// Audit record for every inbound API request authenticated via an API key.
/// Tracks endpoint, response status, timing, and originating IP for security and usage analysis.
/// </summary>
public class ApiKeyAudit
{
    /// <summary>Primary key.</summary>
    public long ApiKeyAuditId { get; set; }

    /// <summary>The API key that was used for this request.</summary>
    public long ApiKeyId { get; set; }

    /// <summary>UTC timestamp when the request was received.</summary>
    public DateTime RequestTimestamp { get; set; }

    /// <summary>Endpoint path that was called (e.g. "POST /api/inbound/leads").</summary>
    public string Endpoint { get; set; } = null!;

    /// <summary>HTTP status code returned to the caller.</summary>
    public int StatusCode { get; set; }

    /// <summary>Total response time in milliseconds.</summary>
    public int ResponseTimeMs { get; set; }

    /// <summary>IP address of the caller (IPv4 or IPv6).</summary>
    public string? IpAddress { get; set; }

    // ── Navigation ────────────────────────────────────────────────────────────

    /// <summary>The API key entity that authenticated this request.</summary>
    public virtual ApiKey ApiKey { get; set; } = null!;
}
