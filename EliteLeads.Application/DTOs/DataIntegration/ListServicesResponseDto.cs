namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for listing configured external services.
/// </summary>
public class ListServicesResponseDto
{
    /// <summary>
    /// The service name.
    /// </summary>
    public string ServiceName { get; set; } = null!;

    /// <summary>
    /// When this service credential was last used (null if never used).
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// Whether this service credential is currently active.
    /// </summary>
    public bool IsActive { get; set; }
}
