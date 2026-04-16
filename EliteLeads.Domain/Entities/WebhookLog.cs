using System;

namespace EliteLeads.Domain.Entities
{
    public class WebhookLog
    {
        public long LogId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string Direction { get; set; }
        public string EventType { get; set; }
        public string Payload { get; set; }
        public int? StatusCode { get; set; }
        public bool IsSuccess { get; set; }
        public DateTime CreatedAt { get; set; }
        public long? WebhookConfigId { get; set; }

        public WebhookConfig WebhookConfig { get; set; }
        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
