namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// Response body returned by POST /api/inbound/leads after a successful lead creation.
/// Designed to give external callers just enough to correlate the created record
/// without exposing internal system details.
/// </summary>
public class InboundLeadResponseDto
{
    /// <summary>EliteLeads-assigned primary key for the new lead.</summary>
    public long LeadId { get; set; }

    /// <summary>Lead first name as stored.</summary>
    public string? FirstName { get; set; }

    /// <summary>Lead last name as stored.</summary>
    public string? LastName { get; set; }

    /// <summary>Email address as stored.</summary>
    public string? Email { get; set; }

    /// <summary>Phone number as stored.</summary>
    public string? Phone { get; set; }

    /// <summary>UTC timestamp when the lead record was created.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Human-readable summary message returned to the caller.</summary>
    public string Message { get; set; } = "Lead created successfully.";
}
