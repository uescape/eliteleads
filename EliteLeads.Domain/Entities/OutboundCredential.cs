using System;

namespace EliteLeads.Domain.Entities
{
    public class OutboundCredential
    {
        public long CredentialId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string ServiceName { get; set; }
        public string CredentialJson { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool? IsDeleted { get; set; }

        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
