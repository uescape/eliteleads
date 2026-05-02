using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Domain.Entities;

public partial class ApplicationUser : IdentityUser<long>
{
    public string? FullName { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? LastLogin { get; set; }
    public long? CreatedBy { get; set; }
    public long? ModifiedBy { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public long? AgencyId { get; set; }
    public string? ThemePreferences { get; set; }
    public long? SubscriptionPlanId { get; set; }
    public string? SubscriptionStatus { get; set; }    // Active / Expired / Trial
    public DateTime? SubscriptionStart { get; set; }
    public DateTime? SubscriptionEnd { get; set; }
    public int LeadQuotaUsed { get; set; }

    public virtual ICollection<Company> CompanyCreatedByNavigations { get; set; } = new List<Company>();

    public virtual ICollection<Company> CompanyModifiedByNavigations { get; set; } = new List<Company>();

    public virtual ICollection<Company> CompanyOwners { get; set; } = new List<Company>();

    public virtual ApplicationUser? CreatedByNavigation { get; set; }

    public virtual ICollection<EmailLog> EmailLogCreatedByNavigations { get; set; } = new List<EmailLog>();

    public virtual ICollection<EmailLog> EmailLogModifiedByNavigations { get; set; } = new List<EmailLog>();

    public virtual ICollection<EmailLog> EmailLogUsers { get; set; } = new List<EmailLog>();

    public virtual ICollection<EmailTemplate> EmailTemplateCreatedByNavigations { get; set; } = new List<EmailTemplate>();

    public virtual ICollection<EmailTemplate> EmailTemplateModifiedByNavigations { get; set; } = new List<EmailTemplate>();

    public virtual ICollection<ImportLog> ImportLogCreatedByNavigations { get; set; } = new List<ImportLog>();

    public virtual ICollection<ImportLog> ImportLogModifiedByNavigations { get; set; } = new List<ImportLog>();

    public virtual ICollection<ImportLog> ImportLogUsers { get; set; } = new List<ImportLog>();

    public virtual ICollection<ApplicationUser> InverseCreatedByNavigation { get; set; } = new List<ApplicationUser>();

    public virtual ICollection<ApplicationUser> InverseModifiedByNavigation { get; set; } = new List<ApplicationUser>();

    public virtual ICollection<Lead> LeadCreatedByNavigations { get; set; } = new List<Lead>();

    public virtual ICollection<LeadHistory> LeadHistories { get; set; } = new List<LeadHistory>();

    public virtual ICollection<Lead> LeadModifiedByNavigations { get; set; } = new List<Lead>();

    public virtual ICollection<Lead> LeadOwners { get; set; } = new List<Lead>();

    public virtual ICollection<Menu> MenuCreatedByNavigations { get; set; } = new List<Menu>();

    public virtual ICollection<Menu> MenuModifiedByNavigations { get; set; } = new List<Menu>();

    public virtual ApplicationUser? ModifiedByNavigation { get; set; }

    public virtual ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();

    public virtual ICollection<SavedSearch> SavedSearchCreatedByNavigations { get; set; } = new List<SavedSearch>();

    public virtual ICollection<SavedSearch> SavedSearchModifiedByNavigations { get; set; } = new List<SavedSearch>();

    public virtual ICollection<SavedSearch> SavedSearchUsers { get; set; } = new List<SavedSearch>();

    public virtual ICollection<UserRole> UserRoleAssignedByNavigations { get; set; } = new List<UserRole>();

    public virtual ICollection<UserRole> UserRoleUsers { get; set; } = new List<UserRole>();

    public virtual Agency? Agency { get; set; }

    public virtual SubscriptionPlan? SubscriptionPlan { get; set; }

    public virtual ICollection<LeadCreditTransaction> CreditTransactions { get; set; } = new List<LeadCreditTransaction>();

    public virtual ICollection<LeadTask> AssignedTasks { get; set; } = new List<LeadTask>();

    public virtual ICollection<LeadActivity> Activities { get; set; } = new List<LeadActivity>();
}
