namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying an outbound credential (never exposing decrypted JSON).
/// </summary>
public class OutboundCredentialDto
{
    /// <summary>
    /// The credential ID.
    /// </summary>
    public long CredentialId { get; set; }

    /// <summary>
    /// The external service name (e.g., "Salesforce", "HubSpot").
    /// </summary>
    public string ServiceName { get; set; } = null!;

    /// <summary>
    /// Masked credential value showing only last 4 characters (e.g., "••••••••abcd").
    /// </summary>
    public string MaskedValue { get; set; } = null!;

    /// <summary>
    /// Whether this credential is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// When the credential was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the credential was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
