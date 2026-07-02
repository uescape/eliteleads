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

    public long? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public long StatusId { get; set; }
    public string? StatusName { get; set; }
    public long? SourceId { get; set; }
    public string? SourceName { get; set; }
    public long? OwnerId { get; set; }
    public string? OwnerName { get; set; }

    public string? MobilePhone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? TwitterHandle { get; set; }
    public string? Website { get; set; }
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Timezone { get; set; }
    public string? Department { get; set; }
    public string? Industry { get; set; }
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    public string? Currency { get; set; }
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }
    public string? UTMSource { get; set; }
    public string? UTMMedium { get; set; }
    public string? UTMCampaign { get; set; }
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }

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

    [MaxLength(50)]
    public string? MobilePhone { get; set; }
    [MaxLength(500)]
    public string? LinkedInUrl { get; set; }
    [MaxLength(100)]
    public string? TwitterHandle { get; set; }
    [MaxLength(500)]
    public string? Website { get; set; }
    [MaxLength(255)]
    public string? AddressLine1 { get; set; }
    [MaxLength(100)]
    public string? City { get; set; }
    [MaxLength(100)]
    public string? State { get; set; }
    [MaxLength(20)]
    public string? PostalCode { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
    [MaxLength(100)]
    public string? Timezone { get; set; }
    [MaxLength(100)]
    public string? Department { get; set; }
    [MaxLength(255)]
    public string? CompanyName { get; set; }
    [MaxLength(100)]
    public string? Industry { get; set; }
    [MaxLength(10)]
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }
    [MaxLength(100)]
    public string? UTMSource { get; set; }
    [MaxLength(100)]
    public string? UTMMedium { get; set; }
    [MaxLength(100)]
    public string? UTMCampaign { get; set; }
    [MaxLength(200)]
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }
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

    [MaxLength(50)]
    public string? MobilePhone { get; set; }
    [MaxLength(500)]
    public string? LinkedInUrl { get; set; }
    [MaxLength(100)]
    public string? TwitterHandle { get; set; }
    [MaxLength(500)]
    public string? Website { get; set; }
    [MaxLength(255)]
    public string? AddressLine1 { get; set; }
    [MaxLength(100)]
    public string? City { get; set; }
    [MaxLength(100)]
    public string? State { get; set; }
    [MaxLength(20)]
    public string? PostalCode { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
    [MaxLength(100)]
    public string? Timezone { get; set; }
    [MaxLength(100)]
    public string? Department { get; set; }
    [MaxLength(255)]
    public string? CompanyName { get; set; }
    [MaxLength(100)]
    public string? Industry { get; set; }
    [MaxLength(10)]
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public bool? DoNotCall { get; set; }
    public bool? DoNotEmail { get; set; }
    [MaxLength(100)]
    public string? UTMSource { get; set; }
    [MaxLength(100)]
    public string? UTMMedium { get; set; }
    [MaxLength(100)]
    public string? UTMCampaign { get; set; }
    [MaxLength(200)]
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }
}

public class LeadSearchDto
{
    public string? Search { get; set; }
    public long? AgencyId { get; set; }
    public long? StatusId { get; set; }
    public long? OwnerId { get; set; }
    public long? CompanyId { get; set; }
    public long? SourceId { get; set; }
    public bool? IsPublic { get; set; }
    public string? LeadRating { get; set; }
    public string? Country { get; set; }
    public string? Industry { get; set; }
    public int? MinScore { get; set; }
    public int? MaxScore { get; set; }
    public bool? DoNotCall { get; set; }
    public bool? DoNotEmail { get; set; }
    public bool? UnassignedOnly { get; set; }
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

public class UpdateNotesDto
{
    public string? Notes { get; set; }
}

public class BulkAssignDto
{
    public List<long> LeadIds { get; set; } = new();
    public long OwnerId { get; set; }
}

public class BulkDeleteDto
{
    public List<long> LeadIds { get; set; } = new();
}

public class BulkStatusChangeDto
{
    public List<long> LeadIds { get; set; } = new();
    public long StatusId { get; set; }
}
