using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities
{
    public class WebhookConfig
    {
        public long WebhookId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string Url { get; set; }
        public string EventTypes { get; set; }
        public string Secret { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool? IsDeleted { get; set; }

        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
        public ICollection<WebhookLog> Logs { get; set; } = new List<WebhookLog>();
    }
}
