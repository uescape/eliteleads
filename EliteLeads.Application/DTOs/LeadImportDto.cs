using System;
using System.Collections.Generic;
using System.Text;

namespace EliteLeads.Application.DTOs
{
    public class LeadImportDto
    {
        // Lead Fields
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string LeadPhone { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;

        // Company Fields
        public string CompanyName { get; set; } = string.Empty;
        public string Industry { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Website { get; set; } = string.Empty;
        public decimal? AnnualRevenue { get; set; } 

    }
}
