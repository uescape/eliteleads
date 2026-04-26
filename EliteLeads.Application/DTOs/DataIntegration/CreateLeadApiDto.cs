using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// Payload accepted by the inbound API lead creation endpoint.
/// External systems post this payload to POST /api/inbound/leads using an X-API-Key header.
/// At least one of <see cref="Email"/> or <see cref="Phone"/> must be supplied.
/// </summary>
public class CreateLeadApiDto
{
    /// <summary>Lead's first name. Required.</summary>
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = null!;

    /// <summary>Lead's last name. Required.</summary>
    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = null!;

    /// <summary>
    /// Lead's email address. Either Email or Phone (or both) must be provided.
    /// </summary>
    [EmailAddress]
    [MaxLength(255)]
    public string? Email { get; set; }

    /// <summary>
    /// Lead's phone number. Either Email or Phone (or both) must be provided.
    /// </summary>
    [MaxLength(50)]
    public string? Phone { get; set; }

    /// <summary>Optional ID of an existing Company in the receiving agency's account.</summary>
    public long? CompanyId { get; set; }

    /// <summary>
    /// Optional ID of a LeadSource lookup record in the receiving agency's account.
    /// When omitted the service automatically uses or creates the "API" source.
    /// </summary>
    public long? SourceId { get; set; }

    /// <summary>Free-text notes to attach to the lead.</summary>
    [MaxLength(4000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Caller-supplied identifier from the originating system.
    /// Stored for traceability and future de-duplication.
    /// </summary>
    [MaxLength(255)]
    public string? ExternalLeadId { get; set; }
}
