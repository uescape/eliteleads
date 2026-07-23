using EliteLeads.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Text;

namespace EliteLeads.Infrastructure.Data
{
    public class EliteLeadsDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, long>
    {
        public EliteLeadsDbContext()
        {
        }

        public EliteLeadsDbContext(DbContextOptions<EliteLeadsDbContext> options)
            : base(options)
        {
        }

        public virtual DbSet<Company> Companies { get; set; }

        public virtual DbSet<EmailLog> EmailLogs { get; set; }

        public virtual DbSet<EmailTemplate> EmailTemplates { get; set; }

        public virtual DbSet<ImportLog> ImportLogs { get; set; }

        public virtual DbSet<ImportJob> ImportJobs { get; set; }

        public virtual DbSet<Lead> Leads { get; set; }

        public virtual DbSet<LeadHistory> LeadHistories { get; set; }
        public virtual DbSet<LeadAcquisition> LeadAcquisitions { get; set; }
        public virtual DbSet<LeadAcquisitionHistory> LeadAcquisitionHistories { get; set; }

        public virtual DbSet<Lookup> Lookups { get; set; }

        public virtual DbSet<Menu> Menus { get; set; }

        public virtual DbSet<ApplicationRole> Roles { get; set; }

        public virtual DbSet<RoleMenu> RoleMenus { get; set; }

        public virtual DbSet<UserMenu> UserMenus { get; set; }
        public virtual DbSet<RolePermission> RolePermissions { get; set; }
        public virtual DbSet<UserPermission> UserPermissions { get; set; }

        public virtual DbSet<SavedSearch> SavedSearches { get; set; }

        public virtual DbSet<Agency> Agencies { get; set; }
        public virtual DbSet<SubscriptionPlan> SubscriptionPlans { get; set; }
        public virtual DbSet<PipelineStage> PipelineStages { get; set; }
        public virtual DbSet<LeadTask> LeadTasks { get; set; }
        public virtual DbSet<LeadActivity> LeadActivities { get; set; }
        public virtual DbSet<Campaign> Campaigns { get; set; }
        public virtual DbSet<CampaignLead> CampaignLeads { get; set; }
        public virtual DbSet<LeadCreditTransaction> LeadCreditTransactions { get; set; }
        public virtual DbSet<MarketplaceConfig> MarketplaceConfigs { get; set; }
        public virtual DbSet<FieldMaskingConfig> FieldMaskingConfigs { get; set; }
        public virtual DbSet<LeadTag> LeadTags { get; set; }
        public virtual DbSet<LeadAcquisitionTag> LeadAcquisitionTags { get; set; }

        public virtual DbSet<Notification> Notifications { get; set; }

        public virtual DbSet<ApiKey> ApiKeys { get; set; }

        public virtual DbSet<ApiKeyAudit> ApiKeyAudits { get; set; }

        public virtual DbSet<OutboundCredential> OutboundCredentials { get; set; }

        public virtual DbSet<WebhookConfig> WebhookConfigs { get; set; }

        public virtual DbSet<WebhookLog> WebhookLogs { get; set; }

        public virtual DbSet<WebhookEventQueue> WebhookEventQueues { get; set; }

        public virtual DbSet<SourceMapping> SourceMappings { get; set; }

        public virtual DbSet<SourceDetectionRule> SourceDetectionRules { get; set; }

        public virtual DbSet<ContactSubmission> ContactSubmissions { get; set; }

        public virtual DbSet<SubscriptionRequest> SubscriptionRequests { get; set; }

        public virtual DbSet<AuditLog> AuditLogs { get; set; }

        public virtual DbSet<PayoutRecord> PayoutRecords { get; set; }

        public virtual DbSet<ApplicationUser> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ===== Map Identity tables to custom names =====
            builder.Entity<ApplicationUser>().ToTable("Users");
            builder.Entity<ApplicationRole>().ToTable("Roles");
            builder.Entity<IdentityUserRole<long>>().ToTable("UserRoles");
            builder.Entity<IdentityUserClaim<long>>().ToTable("UserClaims");
            builder.Entity<IdentityRoleClaim<long>>().ToTable("RoleClaims");
            builder.Entity<IdentityUserLogin<long>>().ToTable("UserLogins");
            builder.Entity<IdentityUserToken<long>>().ToTable("UserTokens");

            builder.Entity<ApplicationUser>(entity =>
            {
                // Self-referencing CreatedBy
                entity.HasOne(u => u.CreatedByNavigation)
                      .WithMany(u => u.InverseCreatedByNavigation)
                      .HasForeignKey(u => u.CreatedBy)
                      .OnDelete(DeleteBehavior.Restrict);

                // Self-referencing ModifiedBy
                entity.HasOne(u => u.ModifiedByNavigation)
                      .WithMany(u => u.InverseModifiedByNavigation)
                      .HasForeignKey(u => u.ModifiedBy)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(u => u.Agency)
                    .WithMany(a => a.Members)
                    .HasForeignKey(u => u.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(u => u.SubscriptionPlan)
                    .WithMany(p => p.Users)
                    .HasForeignKey(u => u.SubscriptionPlanId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.Property(u => u.LeadQuotaUsed).HasDefaultValue(0);

            });

            builder.Entity<ApplicationUser>()
                   .Ignore(u => u.UserRoleAssignedByNavigations);

            builder.Entity<UserRole>(entity =>
            {
                entity.ToTable("UserRoles");

                entity.HasOne(ur => ur.User)
                      .WithMany(u => u.UserRoleUsers)
                      .HasForeignKey(ur => ur.UserId)
                      .IsRequired();

                entity.HasOne(ur => ur.Role)
                      .WithMany(r => r.UserRoles)
                      .HasForeignKey(ur => ur.RoleId)
                      .IsRequired();

                entity.HasOne(ur => ur.AssignedByNavigation)
                      .WithMany(u => u.UserRoleAssignedByNavigations)
                      .HasForeignKey(ur => ur.AssignedBy)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // ===== Map domain relationships to ApplicationUser =====

            builder.Entity<Company>(entity =>
            {
                entity.HasKey(e => e.CompanyId).HasName("PK__Companie__2D971CAC2DEDA1EF");

                entity.HasIndex(e => e.Industry, "IdxCompaniesIndustry");

                entity.HasIndex(e => e.CompanyName, "IdxCompaniesName");

                entity.Property(e => e.AddressLine1)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.AddressLine2)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.AnnualRevenue).HasColumnType("decimal(15, 2)");
                entity.Property(e => e.City)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.CompanyName)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.Country)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Industry)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.Phone)
                    .HasMaxLength(50)
                    .IsUnicode(false);
                entity.Property(e => e.PostalCode)
                    .HasMaxLength(20)
                    .IsUnicode(false);
                entity.Property(e => e.State)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Website)
                    .HasMaxLength(255)
                    .IsUnicode(false);

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.CompanyCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkCompaniesCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.CompanyModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkCompaniesModifiedBy");

                entity.HasOne(d => d.Owner).WithMany(p => p.CompanyOwners)
                    .HasForeignKey(d => d.OwnerId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FkCompaniesUsersOwner");
            });

            builder.Entity<EmailLog>(entity =>
            {
                entity.HasKey(e => e.LogId).HasName("PK__EmailLog__5E5486485751C2A7");

                entity.HasIndex(e => e.SentAt, "IdxEmailLogsSentAt");

                entity.HasIndex(e => e.Status, "IdxEmailLogsStatus");

                entity.HasIndex(e => e.UserId, "IdxEmailLogsUserId");

                entity.Property(e => e.Body).HasColumnType("text");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.ErrorMessage).HasColumnType("text");
                entity.Property(e => e.FromEmail)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.RetryCount).HasDefaultValue(0);
                entity.Property(e => e.SentAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValue("Sent");
                entity.Property(e => e.Subject)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.ToEmail)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.EmailLogCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkEmailLogsCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.EmailLogModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkEmailLogsModifiedBy");

                entity.HasOne(d => d.Template).WithMany(p => p.EmailLogs)
                    .HasForeignKey(d => d.TemplateId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FkEmailLogsTemplate");

                entity.HasOne(d => d.User).WithMany(p => p.EmailLogUsers)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FkEmailLogsUser");
            });

            builder.Entity<EmailTemplate>(entity =>
            {
                entity.HasKey(e => e.TemplateId).HasName("PK__EmailTem__F87ADD27A4DC4949");
                
                entity.HasIndex(e => e.TemplateName, "IdxEmailTemplatesName");

                entity.HasIndex(e => e.TemplateName, "UQ__EmailTem__A6C2DA66130AED95").IsUnique();

                entity.Property(e => e.Body).HasColumnType("text");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.IsHtml).HasDefaultValue(true);
                entity.Property(e => e.Subject)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.TemplateName)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.EmailTemplateCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkEmailTemplatesCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.EmailTemplateModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkEmailTemplatesModifiedBy");
            });

            builder.Entity<ImportLog>(entity =>
            {
                entity.HasKey(e => e.ImportId).HasName("PK__ImportLo__869767EAA015E8A0");

                entity.HasIndex(e => e.UserId, "IdxImportLogsUser");

                entity.Property(e => e.Errors).HasColumnType("text");
                entity.Property(e => e.FileName)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.ImportTime).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.ImportType)
                    .HasMaxLength(20)
                    .IsUnicode(false);
                entity.Property(e => e.Status)
                    .HasMaxLength(20)
                    .IsUnicode(false)
                    .HasDefaultValue("PENDING");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.ImportLogCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkImportLogsCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.ImportLogModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkImportLogsModifiedBy");

                entity.HasOne(d => d.User).WithMany(p => p.ImportLogUsers)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FkImportLogsUsers");
            });

            builder.Entity<Lead>(entity =>
            {
                entity.HasKey(e => e.LeadId).HasName("PK__Leads__73EF78FAAC187201");

                entity.HasIndex(e => e.CompanyId, "IdxLeadsCompany");

                entity.HasIndex(e => e.Email, "IdxLeadsEmail");

                entity.HasIndex(e => e.OwnerId, "IdxLeadsOwner");

                entity.HasIndex(e => e.Phone, "IdxLeadsPhone");

                entity.HasIndex(e => e.StatusId, "IdxLeadsStatus");

                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Email)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.FirstName)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.LastName)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.Notes).HasColumnType("text");
                entity.Property(e => e.Phone)
                    .HasMaxLength(50)
                    .IsUnicode(false);
                entity.Property(e => e.StatusId).HasDefaultValue(1L);
                entity.Property(e => e.Title)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

                entity.Property(e => e.MobilePhone).HasMaxLength(50);
                entity.Property(e => e.LinkedInUrl).HasMaxLength(500);
                entity.Property(e => e.TwitterHandle).HasMaxLength(100);
                entity.Property(e => e.Website).HasMaxLength(500);
                entity.Property(e => e.AddressLine1).HasMaxLength(255);
                entity.Property(e => e.City).HasMaxLength(100);
                entity.Property(e => e.State).HasMaxLength(100);
                entity.Property(e => e.PostalCode).HasMaxLength(20);
                entity.Property(e => e.Country).HasMaxLength(100);
                entity.Property(e => e.Timezone).HasMaxLength(100);
                entity.Property(e => e.Department).HasMaxLength(100);
                entity.Property(e => e.CompanyName).HasMaxLength(255);
                entity.Property(e => e.Industry).HasMaxLength(100);
                entity.Property(e => e.LeadRating).HasMaxLength(10);
                entity.Property(e => e.Budget).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Currency).HasMaxLength(10).HasDefaultValue("USD");
                entity.Property(e => e.DoNotCall).HasDefaultValue(false);
                entity.Property(e => e.DoNotEmail).HasDefaultValue(false);
                entity.Property(e => e.UTMSource).HasMaxLength(100);
                entity.Property(e => e.UTMMedium).HasMaxLength(100);
                entity.Property(e => e.UTMCampaign).HasMaxLength(100);
                entity.Property(e => e.ReferredBy).HasMaxLength(200);

                entity.HasIndex(e => new { e.AgencyId, e.LeadRating }, "IX_Leads_LeadRating");
                entity.HasIndex(e => new { e.AgencyId, e.Country }, "IX_Leads_Country");
                entity.HasIndex(e => new { e.AgencyId, e.Industry }, "IX_Leads_Industry");

                // Covering index for the most common query: leads for an agency, not deleted, sorted by date
                entity.HasIndex(e => new { e.AgencyId, e.IsDeleted, e.CreatedAt }, "IX_Leads_AgencyId_IsDeleted_CreatedAt");
                // Covering index for status-filtered queries within an agency
                entity.HasIndex(e => new { e.AgencyId, e.IsDeleted, e.StatusId }, "IX_Leads_AgencyId_IsDeleted_StatusId");

                entity.HasOne(d => d.Company).WithMany(p => p.Leads)
                    .HasForeignKey(d => d.CompanyId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FkLeadsCompanies");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.LeadCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkLeadsCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.LeadModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkLeadsModifiedBy");

                entity.HasOne(d => d.Owner).WithMany(p => p.LeadOwners)
                    .HasForeignKey(d => d.OwnerId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FkLeadsUsersOwner");

                entity.HasOne(d => d.Agency)
                    .WithMany()
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<LeadHistory>(entity =>
            {
                entity.HasKey(e => e.HistoryId).HasName("PK__LeadHist__4D7B4ABD33DD49ED");

                entity.ToTable("LeadHistory");

                entity.HasIndex(e => e.LeadId, "IdxLeadHistoryLead");

                entity.Property(e => e.ChangeTime).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.ChangeType)
                    .HasMaxLength(20)
                    .IsUnicode(false);

                entity.HasOne(d => d.ChangedByUser).WithMany(p => p.LeadHistories)
                    .HasForeignKey(d => d.ChangedByUserId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FkLeadHistoryUsers");

                entity.HasOne(d => d.Lead).WithMany(p => p.LeadHistories)
                    .HasForeignKey(d => d.LeadId)
                    .HasConstraintName("FkLeadHistoryLeads");
            });

            builder.Entity<LeadAcquisition>(entity =>
            {
                entity.HasKey(e => e.AcquisitionId).HasName("PK__LeadAcqu__C9E1B8F3B0F5A7B6");
                entity.ToTable("LeadAcquisition");
                entity.HasIndex(e => e.CompanyId, "IdxLeadAcquisitionCompany");
                entity.HasIndex(e => e.Email, "IdxLeadAcquisitionEmail");
                entity.HasIndex(e => e.OwnerId, "IdxLeadAcquisitionOwner");
                entity.HasIndex(e => e.Phone, "IdxLeadAcquisitionPhone");
                entity.HasIndex(e => e.StatusId, "IdxLeadAcquisitionStatus");
                entity.HasOne(d => d.Agency)
                    .WithMany(a => a.AcquiredLeads)
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.PipelineStage)
                    .WithMany(p => p.AcquiredLeads)
                    .HasForeignKey(d => d.PipelineStageId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.Campaign)
                    .WithMany()
                    .HasForeignKey(d => d.CampaignId)
                    .OnDelete(DeleteBehavior.NoAction);

                entity.Property(e => e.EstimatedValue).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Currency).HasMaxLength(10).HasDefaultValue("USD");
                entity.Property(e => e.LostReason).HasMaxLength(500);

                entity.HasIndex(e => new { e.AgencyId, e.ExpectedCloseDate }, "IX_LeadAcquisition_ExpectedCloseDate");
                entity.HasIndex(e => new { e.AgencyId, e.NextFollowUpAt }, "IX_LeadAcquisition_NextFollowUpAt");

                entity.HasOne(d => d.Lead)
                    .WithMany()
                    .HasForeignKey(d => d.LeadId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<LeadAcquisitionHistory>(entity =>
            {
                entity.HasKey(e => e.HistoryId);
                entity.HasOne(x => x.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ChangedByUserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<LeadTag>(entity =>
            {
                entity.HasKey(e => e.TagId);
                entity.HasIndex(e => new { e.AgencyId, e.Name }).IsUnique().HasDatabaseName("UQ_LeadTags_AgencyName");
                entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
                entity.Property(e => e.Color).HasMaxLength(20);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(e => e.Agency)
                    .WithMany()
                    .HasForeignKey(e => e.AgencyId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.CreatedByNavigation)
                    .WithMany()
                    .HasForeignKey(e => e.CreatedBy)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            builder.Entity<LeadAcquisitionTag>(entity =>
            {
                entity.HasKey(e => new { e.AcquisitionId, e.TagId });

                entity.HasOne(e => e.Acquisition)
                    .WithMany(a => a.Tags)
                    .HasForeignKey(e => e.AcquisitionId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Tag)
                    .WithMany(t => t.LeadAcquisitionTags)
                    .HasForeignKey(e => e.TagId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<Menu>(entity =>
            {
                entity.HasKey(e => e.MenuId).HasName("PK__Menus__C99ED230349DC569");

                entity.HasIndex(e => e.MenuName, "IdxMenusName");

                entity.HasIndex(e => e.ParentMenuId, "IdxMenusParent");

                entity.HasIndex(e => e.MenuName, "UQ__Menus__B42383E44EFC42F7").IsUnique();

                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.Description).HasColumnType("text");
                entity.Property(e => e.DisplayOrder).HasDefaultValue(0);
                entity.Property(e => e.Icon)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.MenuName)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.MenuPath)
                    .HasMaxLength(255)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.MenuCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkMenusCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.MenuModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkMenusModifiedBy");

                entity.HasOne(d => d.ParentMenu).WithMany(p => p.InverseParentMenu)
                    .HasForeignKey(d => d.ParentMenuId)
                    .HasConstraintName("FkMenusParent");
            });

            builder.Entity<RoleMenu>(entity =>
            {
                entity.HasKey(e => new { e.RoleId, e.MenuId }).HasName("PK__RoleMenu__96632339E7683810");

                entity.HasIndex(e => e.MenuId, "IdxRoleMenusMenuId");

                entity.HasIndex(e => e.RoleId, "IdxRoleMenusRoleId");

                entity.Property(e => e.GrantedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.GrantedByNavigation).WithMany(p => p.RoleMenus)
                    .HasForeignKey(d => d.GrantedBy)
                    .HasConstraintName("FkRoleMenusGrantedBy");

                entity.HasOne(d => d.Menu).WithMany(p => p.RoleMenus)
                    .HasForeignKey(d => d.MenuId)
                    .HasConstraintName("FkRoleMenusMenus");

                entity.HasOne(d => d.Role).WithMany(p => p.RoleMenus)
                    .HasForeignKey(d => d.RoleId)
                    .HasConstraintName("FkRoleMenusRoles");
            });

            builder.Entity<Lookup>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.ToTable("Lookups");

                entity.HasIndex(e => e.TypeCode, "IdxLookupsTypeCode");
                entity.HasIndex(e => new { e.TypeCode, e.DisplayText }, "IdxLookupsTypeDisplay");

                entity.Property(e => e.TypeCode).HasMaxLength(50).IsUnicode(false).IsRequired();
                entity.Property(e => e.SubTypeCode).HasMaxLength(50).IsUnicode(false);
                entity.Property(e => e.DisplayText).HasMaxLength(255).IsRequired();
                entity.Property(e => e.ValueText).HasMaxLength(500);
                entity.Property(e => e.Description).HasColumnType("text");
                entity.Property(e => e.CustomParam).HasMaxLength(500);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedOn).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.Parent).WithMany(d => d.Children)
                    .HasForeignKey(d => d.ParentId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FkLookupsParent");

                entity.HasOne(d => d.CreatedByNavigation).WithMany()
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkLookupsCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany()
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkLookupsModifiedBy");

                entity.HasOne(e => e.Agency)
                      .WithMany()
                      .HasForeignKey(e => e.AgencyId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.MasterLookup)
                      .WithMany()
                      .HasForeignKey(e => e.MasterLookupId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(e => e.UserNavigation)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // UserMenu
            builder.Entity<UserMenu>(entity =>
            {
                entity.HasKey(e => e.UserMenuId);
                entity.HasIndex(e => new { e.UserId, e.MenuId }).IsUnique();
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.Menu)
                      .WithMany()
                      .HasForeignKey(e => e.MenuId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.GrantedByNavigation)
                      .WithMany()
                      .HasForeignKey(e => e.GrantedBy)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // RolePermission
            builder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(e => e.RolePermissionId);
                entity.HasIndex(e => new { e.RoleId, e.Permission }).IsUnique();
                entity.HasOne(e => e.Role)
                      .WithMany()
                      .HasForeignKey(e => e.RoleId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // UserPermission
            builder.Entity<UserPermission>(entity =>
            {
                entity.HasKey(e => e.UserPermissionId);
                entity.HasIndex(e => new { e.UserId, e.Permission }).IsUnique();
                entity.HasOne(e => e.User)
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.GrantedByNavigation)
                      .WithMany()
                      .HasForeignKey(e => e.GrantedBy)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<SavedSearch>(entity =>
            {
                entity.HasKey(e => e.SearchId).HasName("PK__SavedSea__21C535F4F1AEFE15");

                entity.HasIndex(e => e.UserId, "IdxSavedSearchesUser");

                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.SearchName)
                    .HasMaxLength(100)
                    .IsUnicode(false);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.SavedSearchCreatedByNavigations)
                    .HasForeignKey(d => d.CreatedBy)
                    .HasConstraintName("FkSavedSearchesCreatedBy");

                entity.HasOne(d => d.ModifiedByNavigation).WithMany(p => p.SavedSearchModifiedByNavigations)
                    .HasForeignKey(d => d.ModifiedBy)
                    .HasConstraintName("FkSavedSearchesModifiedBy");

                entity.HasOne(d => d.User).WithMany(p => p.SavedSearchUsers)
                    .HasForeignKey(d => d.UserId)
                    .HasConstraintName("FkSavedSearchesUsers");
            });

            // ── SubscriptionPlan ──────────────────────────────────────────────
            builder.Entity<SubscriptionPlan>(entity =>
            {
                entity.HasKey(e => e.PlanId);
                entity.ToTable("SubscriptionPlans");
                entity.Property(e => e.PlanName).HasMaxLength(50).IsRequired();
                entity.Property(e => e.PriceMonthly).HasColumnType("decimal(10,2)");
                entity.Property(e => e.QuotaResetType).HasMaxLength(20);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.UpdatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.UpdatedBy)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── Agency ────────────────────────────────────────────────────────
            builder.Entity<Agency>(entity =>
            {
                entity.HasKey(e => e.AgencyId);
                entity.ToTable("Agencies");
                entity.Property(e => e.AgencyName).HasMaxLength(200).IsRequired();
                entity.Property(e => e.SubscriptionStatus).HasMaxLength(50);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Owner)
                    .WithMany()
                    .HasForeignKey(d => d.OwnerUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.SubscriptionPlan)
                    .WithMany(p => p.Agencies)
                    .HasForeignKey(d => d.SubscriptionPlanId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── PipelineStage ─────────────────────────────────────────────────
            builder.Entity<PipelineStage>(entity =>
            {
                entity.HasKey(e => e.StageId);
                entity.ToTable("PipelineStages");
                entity.Property(e => e.StageName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Color).HasMaxLength(20);
                entity.Property(e => e.IsWon).HasDefaultValue(false);
                entity.Property(e => e.IsLost).HasDefaultValue(false);
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.HasOne(d => d.Agency)
                    .WithMany()
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── Campaign ──────────────────────────────────────────────────────
            builder.Entity<Campaign>(entity =>
            {
                entity.HasKey(e => e.CampaignId);
                entity.ToTable("Campaigns");
                entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Draft");
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Agency)
                    .WithMany(a => a.Campaigns)
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.CreatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ── CampaignLead ──────────────────────────────────────────────────
            builder.Entity<CampaignLead>(entity =>
            {
                entity.HasKey(e => new { e.CampaignId, e.AcquiredLeadId });
                entity.ToTable("CampaignLeads");
                entity.Property(e => e.AddedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Campaign)
                    .WithMany(c => c.CampaignLeads)
                    .HasForeignKey(d => d.CampaignId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.AcquiredLead)
                    .WithMany(a => a.CampaignLeads)
                    .HasForeignKey(d => d.AcquiredLeadId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.AddedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.AddedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ── LeadTask ──────────────────────────────────────────────────────
            builder.Entity<LeadTask>(entity =>
            {
                entity.HasKey(e => e.TaskId);
                entity.ToTable("LeadTasks");
                entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
                entity.Property(e => e.Priority).HasMaxLength(20).HasDefaultValue("Medium");
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.AcquiredLead)
                    .WithMany(a => a.Tasks)
                    .HasForeignKey(d => d.AcquiredLeadId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.Agency)
                    .WithMany()
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.Campaign)
                    .WithMany(c => c.Tasks)
                    .HasForeignKey(d => d.CampaignId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.AssignedTo)
                    .WithMany(u => u.AssignedTasks)
                    .HasForeignKey(d => d.AssignedToUserId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(d => d.CreatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.CreatedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ── LeadActivity ──────────────────────────────────────────────────
            builder.Entity<LeadActivity>(entity =>
            {
                entity.HasKey(e => e.ActivityId);
                entity.ToTable("LeadActivities");
                entity.Property(e => e.ActivityType).HasMaxLength(50).IsRequired();
                entity.Property(e => e.OldValue).HasMaxLength(500);
                entity.Property(e => e.NewValue).HasMaxLength(500);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.AcquiredLead)
                    .WithMany(a => a.Activities)
                    .HasForeignKey(d => d.AcquiredLeadId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.User)
                    .WithMany(u => u.Activities)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ── LeadCreditTransaction ─────────────────────────────────────────
            builder.Entity<LeadCreditTransaction>(entity =>
            {
                entity.HasKey(e => e.TransactionId);
                entity.ToTable("LeadCreditTransactions");
                entity.Property(e => e.Type).HasMaxLength(20).IsRequired();
                entity.Property(e => e.Reason).HasMaxLength(50).IsRequired();
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.Agency)
                    .WithMany(a => a.CreditTransactions)
                    .HasForeignKey(d => d.AgencyId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.User)
                    .WithMany(u => u.CreditTransactions)
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.RelatedLead)
                    .WithMany(l => l.CreditTransactions)
                    .HasForeignKey(d => d.RelatedLeadId)
                    .OnDelete(DeleteBehavior.NoAction);
                entity.HasOne(d => d.CreatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.CreatedBy)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── MarketplaceConfig ─────────────────────────────────────────────
            builder.Entity<MarketplaceConfig>(entity =>
            {
                entity.HasKey(e => e.ConfigId);
                entity.ToTable("MarketplaceConfigs");
                entity.Property(e => e.MinContributionRatio).HasColumnType("decimal(5,2)");
                entity.Property(e => e.IsMarketplaceEnabled).HasDefaultValue(true);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.UpdatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.UpdatedBy)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── FieldMaskingConfig ────────────────────────────────────────────
            builder.Entity<FieldMaskingConfig>(entity =>
            {
                entity.HasKey(e => e.ConfigId);
                entity.ToTable("FieldMaskingConfigs");
                entity.Property(e => e.EntityName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.FieldName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.MaskingFormat).HasMaxLength(20).IsRequired();
                entity.Property(e => e.MaskPattern).HasMaxLength(200);
                entity.Property(e => e.AppliesToPlans).HasMaxLength(200).IsRequired();
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.HasOne(d => d.UpdatedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.UpdatedBy)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── WebhookConfig ────────────────────────────────────────────────
            builder.Entity<WebhookConfig>(entity =>
            {
                entity.HasKey(e => e.WebhookId);
                entity.ToTable("WebhookConfigs");
                entity.Property(e => e.Url).IsRequired().HasMaxLength(2048);
                entity.Property(e => e.EventTypes).IsRequired();
                entity.Property(e => e.Secret).IsRequired().HasMaxLength(500);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getdate())");
                entity.Property(e => e.IsDeleted).HasDefaultValue(false);

                // Multi-tenancy: AgencyId is optional (can be null for user-only webhooks)
                entity.HasOne(e => e.Agency)
                    .WithMany()
                    .HasForeignKey(e => e.AgencyId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Index for efficient filtering by event type and status
                entity.HasIndex(e => new { e.IsActive, e.IsDeleted, e.AgencyId, e.UserId })
                    .HasName("IX_WebhookConfig_Active_Agency_User");
            });

            // ── WebhookLog ───────────────────────────────────────────────────
            builder.Entity<WebhookLog>(entity =>
            {
                entity.HasKey(e => e.LogId);
                entity.ToTable("WebhookLogs");
                entity.Property(e => e.Direction).IsRequired().HasMaxLength(20);
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Payload).HasColumnType("text").IsRequired();
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

                // Multi-tenancy: AgencyId is optional
                entity.HasOne(e => e.Agency)
                    .WithMany()
                    .HasForeignKey(e => e.AgencyId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.WebhookConfig)
                    .WithMany(w => w.Logs)
                    .HasForeignKey(e => e.WebhookConfigId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Index for efficient filtering by webhook and time
                entity.HasIndex(e => new { e.WebhookConfigId, e.CreatedAt })
                    .HasName("IX_WebhookLog_WebhookId_CreatedAt");

                // Index for multi-tenancy filtering
                entity.HasIndex(e => new { e.AgencyId, e.UserId, e.CreatedAt })
                    .HasName("IX_WebhookLog_Agency_User_CreatedAt");
            });

            // ── WebhookEventQueue ────────────────────────────────────────────────
            builder.Entity<WebhookEventQueue>(entity =>
            {
                entity.HasKey(e => e.WebhookEventQueueId);
                entity.ToTable("WebhookEventQueues");

                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.LeadDataJson).IsRequired().HasColumnType("nvarchar(max)");
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.AttemptCount).HasDefaultValue(0);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

                entity.HasOne(e => e.WebhookConfig)
                    .WithMany()
                    .HasForeignKey(e => e.WebhookConfigId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Primary polling index: background job queries by status + next retry time
                entity.HasIndex(e => new { e.Status, e.NextRetryAt })
                    .HasName("IX_WebhookEventQueue_Status_NextRetryAt");

                // Index for querying all pending items for a specific webhook
                entity.HasIndex(e => e.WebhookConfigId)
                    .HasName("IX_WebhookEventQueue_WebhookConfigId");
            });

            // ── ImportJob ────────────────────────────────────────────────────
            builder.Entity<ImportJob>(entity =>
            {
                entity.HasKey(e => e.ImportJobId);
                entity.ToTable("ImportJobs");

                entity.Property(e => e.FileName).IsRequired().HasMaxLength(500);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(20).HasDefaultValue("Queued");
                entity.Property(e => e.FilePath).HasMaxLength(1000);
                entity.Property(e => e.ErrorMessage).HasColumnType("nvarchar(max)");
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
                entity.Property(e => e.TotalRows).HasDefaultValue(0);
                entity.Property(e => e.ProcessedRows).HasDefaultValue(0);
                entity.Property(e => e.SuccessCount).HasDefaultValue(0);
                entity.Property(e => e.FailureCount).HasDefaultValue(0);
                entity.Property(e => e.DuplicateCount).HasDefaultValue(0);

                // Primary polling index: queuing query needs (Status, UserId, AgencyId)
                entity.HasIndex(e => new { e.UserId, e.AgencyId, e.Status })
                    .HasName("IX_ImportJob_User_Agency_Status");

                // Supporting index for time-ordered listing
                entity.HasIndex(e => new { e.Status, e.CreatedAt })
                    .HasName("IX_ImportJob_Status_CreatedAt");

                entity.HasOne(e => e.User)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Agency)
                    .WithMany()
                    .HasForeignKey(e => e.AgencyId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // ── ApiKeyAudit ──────────────────────────────────────────────────
            builder.Entity<ApiKeyAudit>(entity =>
            {
                entity.HasKey(e => e.ApiKeyAuditId);
                entity.ToTable("ApiKeyAudits");

                entity.Property(e => e.Endpoint)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.IpAddress)
                    .HasMaxLength(45); // IPv6 max length

                entity.Property(e => e.RequestTimestamp)
                    .IsRequired();

                entity.HasOne(e => e.ApiKey)
                    .WithMany()
                    .HasForeignKey(e => e.ApiKeyId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Index for high-frequency audit log queries
                entity.HasIndex(e => new { e.ApiKeyId, e.RequestTimestamp })
                    .HasName("IX_ApiKeyAudit_KeyId_Timestamp");

                // Index for time-range queries across all keys
                entity.HasIndex(e => e.RequestTimestamp)
                    .HasName("IX_ApiKeyAudit_Timestamp");
            });

            // ── SourceDetectionRule ──────────────────────────────────────────
            builder.Entity<SourceDetectionRule>(entity =>
            {
                entity.HasKey(e => e.SourceDetectionRuleId);
                entity.ToTable("SourceDetectionRules");

                entity.Property(e => e.RuleType)
                    .IsRequired()
                    .HasMaxLength(30)
                    .HasConversion<string>();

                entity.Property(e => e.FieldName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.Operator)
                    .IsRequired()
                    .HasMaxLength(30)
                    .HasConversion<string>();

                entity.Property(e => e.Value)
                    .IsRequired()
                    .HasMaxLength(500);

                entity.Property(e => e.Priority).HasDefaultValue(100);
                entity.Property(e => e.IsActive).HasDefaultValue(true);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getutcdate())");

                entity.HasOne(e => e.SourceMapping)
                    .WithMany(sm => sm.DetectionRules)
                    .HasForeignKey(e => e.MappingId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Agency)
                    .WithMany()
                    .HasForeignKey(e => e.AgencyId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Primary query pattern: rules for a mapping, in priority order
                entity.HasIndex(e => new { e.MappingId, e.Priority, e.IsActive })
                    .HasName("IX_SourceDetectionRule_MappingId_Priority");

                // Agency-scoped lookup
                entity.HasIndex(e => new { e.AgencyId, e.IsActive })
                    .HasName("IX_SourceDetectionRule_AgencyId_Active");
            });

            // ── ApiKey ───────────────────────────────────────────────────────
            builder.Entity<ApiKey>(entity =>
            {
                entity.HasKey(e => e.ApiKeyId);
                entity.ToTable("ApiKeys");
            });

            // ── OutboundCredential ───────────────────────────────────────────
            builder.Entity<OutboundCredential>(entity =>
            {
                entity.HasKey(e => e.CredentialId);
                entity.ToTable("OutboundCredentials");
            });

            // ── SourceMapping ────────────────────────────────────────────────
            builder.Entity<SourceMapping>(entity =>
            {
                entity.HasKey(e => e.MappingId);
                entity.ToTable("SourceMappings");
            });

            // ── Notification ──────────────────────────────────────────────────
            builder.Entity<Notification>(e =>
            {
                e.HasKey(n => n.NotificationId);
                e.HasIndex(n => new { n.UserId, n.IsRead });
                e.HasIndex(n => n.CreatedAt);
                e.HasOne(n => n.User)
                 .WithMany()
                 .HasForeignKey(n => n.UserId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ── Lead: performance indexes ─────────────────────────────────────
            builder.Entity<Lead>(entity =>
            {
                // Duplicate detection by email (scoped to agency)
                entity.HasIndex(e => new { e.AgencyId, e.Email })
                    .HasName("IX_Lead_AgencyId_Email");

                // Duplicate detection by phone (scoped to agency)
                entity.HasIndex(e => new { e.AgencyId, e.Phone })
                    .HasName("IX_Lead_AgencyId_Phone");

                // Source filtering
                entity.HasIndex(e => new { e.AgencyId, e.SourceId })
                    .HasName("IX_Lead_AgencyId_SourceId");

                // Owner filtering
                entity.HasIndex(e => new { e.AgencyId, e.OwnerId })
                    .HasName("IX_Lead_AgencyId_OwnerId");

                // Recent leads: descending on CreatedAt
                entity.HasIndex(e => new { e.AgencyId, e.CreatedAt })
                    .HasName("IX_Lead_AgencyId_CreatedAt");
            });

            // ── AuditLog ──────────────────────────────────────────────────────
            builder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.LogId);
                entity.ToTable("AuditLogs");
                entity.Property(e => e.EntityType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Action).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Details).HasMaxLength(2000);
                entity.Property(e => e.IpAddress).HasMaxLength(50);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasIndex(e => new { e.AgencyId, e.CreatedAt });
            });

            // ── PayoutRecord ──────────────────────────────────────────────────
            builder.Entity<PayoutRecord>(entity =>
            {
                entity.HasKey(e => e.PayoutId);
                entity.ToTable("PayoutRecords");
                entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Currency).IsRequired().HasMaxLength(10);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Period).IsRequired().HasMaxLength(50);
                entity.Property(e => e.Method).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Notes).HasMaxLength(500);
                entity.HasIndex(e => new { e.AgencyId, e.CreatedAt });
            });

            // ── SubscriptionRequest ───────────────────────────────────────────
            builder.Entity<SubscriptionRequest>(entity =>
            {
                entity.HasKey(e => e.SubscriptionRequestId);
                entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Pending");
                entity.Property(e => e.RequestedAgencyName).HasMaxLength(200);
                entity.Property(e => e.RejectionReason).HasMaxLength(500);

                entity.HasIndex(e => new { e.UserId, e.Status });
                entity.HasIndex(e => e.Status);

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FkSubscriptionRequestsUser");

                entity.HasOne(d => d.RequestedPlan)
                    .WithMany()
                    .HasForeignKey(d => d.RequestedPlanId)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FkSubscriptionRequestsPlan");

                entity.HasOne(d => d.ReviewedByNavigation)
                    .WithMany()
                    .HasForeignKey(d => d.ReviewedBy)
                    .OnDelete(DeleteBehavior.Restrict)
                    .HasConstraintName("FkSubscriptionRequestsReviewer");
            });
        }
    }
}
