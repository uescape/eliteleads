using System;
using System.Collections.Generic;

namespace EliteLeads.Application.DTOs
{
    public class LeadImportDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string LeadPhone { get; set; } = string.Empty;
        public string MobilePhone { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string PostalCode { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public string LinkedInUrl { get; set; } = string.Empty;
        public string Website { get; set; } = string.Empty;
        public string LeadRating { get; set; } = string.Empty;
        public int? LeadScore { get; set; }
        public decimal? Budget { get; set; }
        public bool DoNotCall { get; set; }
        public bool DoNotEmail { get; set; }
        public string UTMSource { get; set; } = string.Empty;
        public string UTMMedium { get; set; } = string.Empty;
        public string UTMCampaign { get; set; } = string.Empty;
        public string ReferredBy { get; set; } = string.Empty;
        public decimal? AnnualRevenue { get; set; }
    }
}
