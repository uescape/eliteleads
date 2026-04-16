namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for updating an API key (partial updates).
/// </summary>
public class UpdateApiKeyDto
{
    /// <summary>
    /// Updated friendly name for the API key.
    /// </summary>
    public string? KeyName { get; set; }

    /// <summary>
    /// Whether the key should be active or inactive.
    /// </summary>
    public bool? IsActive { get; set; }
}
