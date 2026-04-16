using System;

namespace EliteLeads.Domain.Entities
{
    public class SourceMapping
    {
        public long MappingId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string MappingType { get; set; }    // "CsvProfile" | "ApiKeyTag" | "WebhookTag"
        public string Name { get; set; }
        public long? TargetId { get; set; }        // ApiKeyId or WebhookId (for tag types)
        public string ConfigJson { get; set; }     // JSON: CsvProfile has {"firstName":"...","lastName":"...","phone":"...","email":"..."}, tags have {"sourceLabel":"..."}
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool? IsDeleted { get; set; }

        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
