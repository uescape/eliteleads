using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace EliteLeads.Domain.Entities
{
    public class LeadAcquisition
    {
        [Key]
        public long AcquisitionId { get; set; }
        public long? LeadId { get; set; }
        public virtual Lead? Lead { get; set; }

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

        public long? AgencyId { get; set; }
        public long? PipelineStageId { get; set; }
        public long? CampaignId { get; set; }
        public DateTime? AcquiredAt { get; set; }

        // Deal / Opportunity
        public decimal? EstimatedValue { get; set; }
        public string? Currency { get; set; }
        public DateTime? ExpectedCloseDate { get; set; }
        public int? Probability { get; set; }

        // Outcome
        public DateTime? WonAt { get; set; }
        public DateTime? LostAt { get; set; }
        public string? LostReason { get; set; }

        // Follow-up tracking
        public DateTime? LastContactedAt { get; set; }
        public DateTime? NextFollowUpAt { get; set; }

        public virtual Company? Company { get; set; }

        public virtual ApplicationUser? CreatedByNavigation { get; set; }

        public virtual ICollection<LeadHistory> LeadHistories { get; set; } = new List<LeadHistory>();

        public virtual ApplicationUser? ModifiedByNavigation { get; set; }

        public virtual ApplicationUser Owner { get; set; } = null!;

        public virtual Lookup? Source { get; set; }

        public virtual Lookup Status { get; set; } = null!;

        public virtual Agency? Agency { get; set; }

        public virtual PipelineStage? PipelineStage { get; set; }

        public virtual Campaign? Campaign { get; set; }

        public virtual ICollection<LeadTask> Tasks { get; set; } = new List<LeadTask>();

        public virtual ICollection<LeadActivity> Activities { get; set; } = new List<LeadActivity>();

        public virtual ICollection<CampaignLead> CampaignLeads { get; set; } = new List<CampaignLead>();

        public virtual ICollection<LeadAcquisitionTag> Tags { get; set; } = new List<LeadAcquisitionTag>();
    }
}
