using System;

namespace EliteLeads.Domain.Entities
{
    public class FetchLog
    {
        public long LogId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public long ConnectorId { get; set; }
        public int RecordsFetched { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime FetchedAt { get; set; }

        // Navigation properties
        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
        public ApiConnector Connector { get; set; }
    }
}
