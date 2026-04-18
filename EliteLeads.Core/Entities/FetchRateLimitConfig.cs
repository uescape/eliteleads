using System;

namespace EliteLeads.Domain.Entities
{
    public class FetchRateLimitConfig
    {
        public long ConfigId { get; set; }
        public long? AgencyId { get; set; }
        public int FetchesPerDay { get; set; }
        public int FetchesPerWeek { get; set; }
        public int FetchesPerMonth { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Navigation properties
        public Agency Agency { get; set; }
    }
}
