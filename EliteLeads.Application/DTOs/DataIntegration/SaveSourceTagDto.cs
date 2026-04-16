namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for creating or updating a source tag (API key tag or webhook tag).
/// </summary>
public class SaveSourceTagDto
{
    /// <summary>
    /// The source label to associate with the API key or webhook (e.g., "Facebook Ads", "LinkedIn Leads").
    /// </summary>
    public string SourceLabel { get; set; } = null!;
}
