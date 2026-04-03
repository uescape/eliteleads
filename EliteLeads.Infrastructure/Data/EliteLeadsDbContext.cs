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

        public virtual DbSet<Lead> Leads { get; set; }

        public virtual DbSet<LeadHistory> LeadHistories { get; set; }
        public virtual DbSet<LeadAcquisition> LeadAcuisitions { get; set; }
        public virtual DbSet<LeadAcquisitionHistory> LeadAcquisitionHistories { get; set; }

        public virtual DbSet<LeadSource> LeadSources { get; set; }

        public virtual DbSet<Lookup> Lookups { get; set; }

        public virtual DbSet<LeadStatus> LeadStatuses { get; set; }

        public virtual DbSet<Menu> Menus { get; set; }

        public virtual DbSet<ApplicationRole> Roles { get; set; }

        public virtual DbSet<RoleMenu> RoleMenus { get; set; }

        public virtual DbSet<SavedSearch> SavedSearches { get; set; }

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

                entity.HasOne(d => d.Source).WithMany(p => p.Leads)
                    .HasForeignKey(d => d.SourceId)
                    .OnDelete(DeleteBehavior.SetNull)
                    .HasConstraintName("FkLeadsLeadSources");

                entity.HasOne(d => d.Status).WithMany(p => p.Leads)
                    .HasForeignKey(d => d.StatusId)
                    .OnDelete(DeleteBehavior.ClientSetNull)
                    .HasConstraintName("FkLeadsLeadStatuses");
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
            });

            builder.Entity<LeadAcquisitionHistory>()
                .HasOne(x => x.ChangedByUser)
                .WithMany()
                .HasForeignKey(x => x.ChangedByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<LeadSource>(entity =>
            {
                entity.HasKey(e => e.SourceId).HasName("PK__LeadSour__16E01919AE03F783");

                entity.HasIndex(e => e.SourceName, "UQ__LeadSour__3C28DC17FD5B0327").IsUnique();

                entity.Property(e => e.Description).HasColumnType("text");
                entity.Property(e => e.SourceName)
                    .HasMaxLength(50)
                    .IsUnicode(false);
            });

            builder.Entity<LeadStatus>(entity =>
            {
                entity.HasKey(e => e.StatusId).HasName("PK__LeadStat__C8EE20638208CCFE");

                entity.HasIndex(e => e.StatusName, "UQ__LeadStat__05E7698A42298A2F").IsUnique();

                entity.Property(e => e.Description).HasColumnType("text");
                entity.Property(e => e.StatusName)
                    .HasMaxLength(50)
                    .IsUnicode(false);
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
        }
    }
}
