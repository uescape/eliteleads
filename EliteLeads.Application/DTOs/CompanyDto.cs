using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class CompanyResponseDto
{
    public long CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? Industry { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    public decimal? AnnualRevenue { get; set; }
    public int? EmployeeCount { get; set; }
    public long? OwnerId { get; set; }
    public string? OwnerName { get; set; }
    public int LeadCount { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class CreateCompanyDto
{
    [Required]
    [MaxLength(255)]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Industry { get; set; }

    [MaxLength(255)]
    public string? AddressLine1 { get; set; }

    [MaxLength(255)]
    public string? AddressLine2 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(255)]
    public string? Website { get; set; }

    public decimal? AnnualRevenue { get; set; }
    public int? EmployeeCount { get; set; }
}

public class UpdateCompanyDto
{
    [MaxLength(255)]
    public string? CompanyName { get; set; }

    [MaxLength(100)]
    public string? Industry { get; set; }

    [MaxLength(255)]
    public string? AddressLine1 { get; set; }

    [MaxLength(255)]
    public string? AddressLine2 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? PostalCode { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(255)]
    public string? Website { get; set; }

    public decimal? AnnualRevenue { get; set; }
    public int? EmployeeCount { get; set; }
}

public class CompanySearchDto
{
    public string? Search { get; set; }
    public string? Industry { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CompanyName";
    public bool SortDesc { get; set; } = false;
}
