using System;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying a source tag (API key tag or webhook tag).
/// </summary>
public class SourceTagDto
{
    /// <summary>
    /// The unique mapping ID.
    /// </summary>
    public long MappingId { get; set; }

    /// <summary>
    /// The type of mapping: "ApiKeyTag" or "WebhookTag".
    /// </summary>
    public string MappingType { get; set; } = null!;

    /// <summary>
    /// User-assigned name for this tag.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// The source label associated with this tag (e.g., "Facebook Ads", "LinkedIn Leads").
    /// </summary>
    public string SourceLabel { get; set; } = null!;

    /// <summary>
    /// The ID of the API key or webhook being tagged.
    /// </summary>
    public long? TargetId { get; set; }

    /// <summary>
    /// When this tag was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
