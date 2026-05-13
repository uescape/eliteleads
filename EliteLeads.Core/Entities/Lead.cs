using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class Lead
{
    public long LeadId { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Title { get; set; }

    public long? CompanyId { get; set; }

    public long StatusId { get; set; }

    public long? SourceId { get; set; }

    public long OwnerId { get; set; }

    public string? Notes { get; set; }

    public string? CustomFields { get; set; }

    public long? CreatedBy { get; set; }

    public long? ModifiedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool? IsDeleted { get; set; }
    public bool? IsPublic { get; set; }

    // Contact: additional channels
    public string? MobilePhone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? TwitterHandle { get; set; }
    public string? Website { get; set; }

    // Location
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Timezone { get; set; }

    // Professional
    public string? Department { get; set; }
    public string? CompanyName { get; set; }
    public string? Industry { get; set; }

    // Qualification
    public string? LeadRating { get; set; }  // Cold | Warm | Hot
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    public string? Currency { get; set; }

    // Contact preferences
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }

    // Attribution
    public string? UTMSource { get; set; }
    public string? UTMMedium { get; set; }
    public string? UTMCampaign { get; set; }
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }

    public long? AgencyId { get; set; }

    public virtual Company? Company { get; set; }

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ICollection<LeadHistory> LeadHistories { get; set; } = new List<LeadHistory>();

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ApplicationUser Owner { get; set; } = null!;

    public virtual Lookup? Source { get; set; }

    public virtual Lookup Status { get; set; } = null!;

    public virtual Agency? Agency { get; set; }

    public virtual ICollection<LeadCreditTransaction> CreditTransactions { get; set; } = new List<LeadCreditTransaction>();
}
