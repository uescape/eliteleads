using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for updating an existing outbound credential (partial update).
/// </summary>
public class UpdateCredentialDto
{
    /// <summary>
    /// Optional new service name. If provided, must be between 1 and 50 characters.
    /// </summary>
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Service name must be between 1 and 50 characters")]
    public string? ServiceName { get; set; }

    /// <summary>
    /// Optional active status.
    /// </summary>
    public bool? IsActive { get; set; }
}
