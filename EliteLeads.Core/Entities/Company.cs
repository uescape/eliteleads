using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class Company
{
    public long CompanyId { get; set; }

    public string CompanyName { get; set; } = null!;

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

    public string? CustomFields { get; set; }

    public long? OwnerId { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ICollection<Lead> Leads { get; set; } = new List<Lead>();

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ApplicationUser? Owner { get; set; }
}
