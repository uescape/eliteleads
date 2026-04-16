using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating a new API key.
/// </summary>
public class CreateApiKeyDto
{
    /// <summary>
    /// Friendly name for the API key.
    /// </summary>
    [Required(ErrorMessage = "Key name is required")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Key name must be between 1 and 100 characters")]
    public string KeyName { get; set; } = null!;
}
