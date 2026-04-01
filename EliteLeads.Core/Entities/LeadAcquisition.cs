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

        public virtual Company? Company { get; set; }

        public virtual ApplicationUser? CreatedByNavigation { get; set; }

        public virtual ICollection<LeadHistory> LeadHistories { get; set; } = new List<LeadHistory>();

        public virtual ApplicationUser? ModifiedByNavigation { get; set; }

        public virtual ApplicationUser Owner { get; set; } = null!;

        public virtual LeadSource? Source { get; set; }

        public virtual LeadStatus Status { get; set; } = null!;
    }
}
