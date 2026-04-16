using System;

namespace EliteLeads.Domain.Entities
{
    public class ApiKey
    {
        public long ApiKeyId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string KeyName { get; set; }
        public string KeyPrefix { get; set; }
        public string KeyHash { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public bool? IsDeleted { get; set; }

        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
