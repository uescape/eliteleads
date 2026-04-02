using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class LeadResponseDto
{
    public long LeadId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public bool? IsPublic { get; set; }

    // Related data
    public long? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public long StatusId { get; set; }
    public string? StatusName { get; set; }
    public long? SourceId { get; set; }
    public string? SourceName { get; set; }
    public long OwnerId { get; set; }
    public string? OwnerName { get; set; }

    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateLeadDto
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Title { get; set; }

    public long? CompanyId { get; set; }
    public long? SourceId { get; set; }
    public string? Notes { get; set; }
    public bool IsPublic { get; set; }
}

public class UpdateLeadDto
{
    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? LastName { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Title { get; set; }

    public long? CompanyId { get; set; }
    public long? StatusId { get; set; }
    public long? SourceId { get; set; }
    public long? OwnerId { get; set; }
    public string? Notes { get; set; }
    public bool? IsPublic { get; set; }
}

public class LeadSearchDto
{
    public string? Search { get; set; }
    public long? StatusId { get; set; }
    public long? OwnerId { get; set; }
    public long? CompanyId { get; set; }
    public bool? IsPublic { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDesc { get; set; } = true;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
