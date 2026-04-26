namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// Compact lead snapshot embedded in every webhook event payload.
/// Contains the data external systems need to identify and act on the lead.
/// Sensitive fields (e.g., full credit card numbers) are never included here.
/// </summary>
public class WebhookLeadDataDto
{
    /// <summary>EliteLeads primary key for the lead.</summary>
    public long LeadId { get; set; }

    /// <summary>Lead's first name.</summary>
    public string? FirstName { get; set; }

    /// <summary>Lead's last name.</summary>
    public string? LastName { get; set; }

    /// <summary>Lead's email address.</summary>
    public string? Email { get; set; }

    /// <summary>Lead's phone number.</summary>
    public string? Phone { get; set; }

    /// <summary>Company name associated with the lead (if any).</summary>
    public string? Company { get; set; }

    /// <summary>Human-readable lead source label (e.g., "API", "Website", "Import").</summary>
    public string? Source { get; set; }

    /// <summary>Human-readable lead status label (e.g., "New", "Contacted", "Qualified").</summary>
    public string? Status { get; set; }

    /// <summary>User ID of the lead owner/assignee.</summary>
    public long? OwnerId { get; set; }

    /// <summary>Agency ID that owns this lead (for multi-tenant filtering on the recipient side).</summary>
    public long? AgencyId { get; set; }

    /// <summary>UTC timestamp when the lead was created in EliteLeads.</summary>
    public DateTime? CreatedAt { get; set; }
}
