using System;
using System.Collections.Generic;

namespace EliteLeads.Application.DTOs.DataIntegration;

/// <summary>
/// DTO for displaying a saved CSV column mapping profile.
/// </summary>
public class CsvProfileDto
{
    /// <summary>
    /// The unique mapping ID.
    /// </summary>
    public long MappingId { get; set; }

    /// <summary>
    /// User-assigned name for this profile.
    /// </summary>
    public string Name { get; set; } = null!;

    /// <summary>
    /// The column mapping dictionary (e.g., { "firstName": "First Name", "lastName": "Last Name" }).
    /// </summary>
    public Dictionary<string, string> ColumnMap { get; set; } = new();

    /// <summary>
    /// When this profile was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When this profile was last updated.
    /// </summary>
    public DateTime UpdatedAt { get; set; }
}
