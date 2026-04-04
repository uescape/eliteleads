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
