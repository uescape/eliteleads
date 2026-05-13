using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class LeadTagDto
{
    public long TagId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Color { get; set; }
}

public class CreateLeadTagDto
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Color { get; set; }
}

public class AssignTagsDto
{
    public long[] TagIds { get; set; } = Array.Empty<long>();
}
