using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating a new outbound credential.
/// </summary>
public class CreateCredentialDto
{
    /// <summary>
    /// The external service name (e.g., "Salesforce", "HubSpot").
    /// Must be between 1 and 50 characters.
    /// </summary>
    [Required(ErrorMessage = "Service name is required")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Service name must be between 1 and 50 characters")]
    public string ServiceName { get; set; } = null!;

    /// <summary>
    /// The credential JSON (arbitrary JSON structure for the external service).
    /// Must be valid JSON and not empty.
    /// </summary>
    [Required(ErrorMessage = "Credential JSON is required")]
    public string CredentialJson { get; set; } = null!;
}
