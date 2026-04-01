using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Domain.Entities;

public partial class UserToken : IdentityUserToken<long>
{
    public long TokenId { get; set; } // Your PK
    public string TokenType { get; set; } = null!; // You can map this to Identity's 'Name'
    public string Token { get; set; } = null!; 
    public DateTime ExpiryDate { get; set; }
    public bool? IsUsed { get; set; }
    public long? CreatedBy { get; set; }
    public long? ModifiedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool? IsDeleted { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual ApplicationUser? CreatedByNavigation { get; set; }
    public virtual ApplicationUser? ModifiedByNavigation { get; set; }
}
