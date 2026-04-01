using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public partial class UserRole : IdentityUserRole<long>
{
    public ApplicationUser User { get; set; }
    public ApplicationRole Role { get; set; }

    public long? AssignedBy { get; set; }
    public ApplicationUser AssignedByNavigation { get; set; }
}
