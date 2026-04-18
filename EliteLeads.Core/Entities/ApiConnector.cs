using System;

namespace EliteLeads.Domain.Entities
{
    public class ApiConnector
    {
        public long ConnectorId { get; set; }
        public long? AgencyId { get; set; }
        public long UserId { get; set; }
        public string Name { get; set; }
        public string Url { get; set; }
        public string Method { get; set; }       // GET, POST, etc.
        public string AuthType { get; set; }     // Bearer, ApiKey, Basic, etc.
        public string CredentialEncrypted { get; set; }
        public string? HeadersJson { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool? IsDeleted { get; set; }

        // Navigation properties
        public Agency Agency { get; set; }
        public ApplicationUser User { get; set; }
    }
}
