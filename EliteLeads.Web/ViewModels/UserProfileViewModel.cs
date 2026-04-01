using System.Collections.Generic;

namespace EliteLeads.Web.ViewModels
{
    public class UserProfileViewModel
    {
        public long UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? CurrentRole { get; set; }
        public List<string> AvailableRoles { get; set; } = new List<string>();
    }
}
