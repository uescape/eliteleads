using System;

namespace EliteLeads.Domain.Entities
{
    public class SourceMapping
    {
        public long MappingId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string MappingType { get; set; }
        public string Name { get; set; }
        public long? TargetId { get; set; }
        public string ConfigJson { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool? IsDeleted { get; set; }

        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
