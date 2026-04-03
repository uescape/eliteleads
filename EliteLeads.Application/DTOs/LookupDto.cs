using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class LookupResponseDto
{
    public long Id { get; set; }
    public string TypeCode { get; set; } = string.Empty;
    public string? SubTypeCode { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public string? ValueText { get; set; }
    public string? Description { get; set; }
    public string? CustomParam { get; set; }
    public long? ParentId { get; set; }
    public string? ParentDisplayText { get; set; }
    public bool IsActive { get; set; }
    public DateTime? CreatedOn { get; set; }
}

public class CreateLookupDto
{
    [Required]
    [MaxLength(50)]
    public string TypeCode { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? SubTypeCode { get; set; }

    [Required]
    [MaxLength(255)]
    public string DisplayText { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ValueText { get; set; }

    public string? Description { get; set; }

    [MaxLength(500)]
    public string? CustomParam { get; set; }

    public long? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UpdateLookupDto
{
    [MaxLength(50)]
    public string? SubTypeCode { get; set; }

    [MaxLength(255)]
    public string? DisplayText { get; set; }

    [MaxLength(500)]
    public string? ValueText { get; set; }

    public string? Description { get; set; }

    [MaxLength(500)]
    public string? CustomParam { get; set; }

    public long? ParentId { get; set; }
    public bool? IsActive { get; set; }
}
