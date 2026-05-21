# Lead Data Enrichment Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add 24 new fields to Lead, 9 to LeadAcquisition, a structured LeadTag system, and surface them across all layers — domain → EF → DTOs → services → API → Angular.

**Architecture:** Wide-table approach (nullable columns on existing tables). Tags use two new tables: `LeadTags` (agency-scoped catalog) and `LeadAcquisitionTags` (junction). All existing API contracts remain unchanged — new fields are additive.

**Tech Stack:** ASP.NET Core 10, EF Core Code First, Angular standalone components, PrimeNG

---

## File Map

**Create:**
- `EliteLeads.Core/Entities/LeadTag.cs`
- `EliteLeads.Core/Entities/LeadAcquisitionTag.cs`
- `EliteLeads.Application/DTOs/LeadTagDto.cs`
- `EliteLeads.Application/Interfaces/ILeadTagService.cs`
- `EliteLeads.Application/Services/LeadTagService.cs`
- `EliteLeads.API/Controllers/LeadTagsController.cs`
- `frontend/eliteleads-ui/src/app/core/models/lead-tag.model.ts`

**Modify:**
- `EliteLeads.Core/Entities/Lead.cs`
- `EliteLeads.Core/Entities/LeadAcquisition.cs`
- `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`
- `EliteLeads.Application/DTOs/LeadDto.cs`
- `EliteLeads.Application/DTOs/WorkflowDto.cs`
- `EliteLeads.Application/DTOs/LeadImportDto.cs`
- `EliteLeads.Application/Interfaces/ILeadWorkflowService.cs`
- `EliteLeads.Application/Services/LeadService.cs`
- `EliteLeads.Application/Services/LeadWorkflowService.cs`
- `EliteLeads.API/Controllers/WorkflowController.cs`
- `EliteLeads.API/Program.cs`
- `frontend/eliteleads-ui/src/app/core/models/lead.model.ts`
- `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts`
- `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts`
- `frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts`
- `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts`
- `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html`
- `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.ts`
- `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.html`
- `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts`
- `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html`

---

## Task 1: Extend Lead entity (+24 fields)

**Files:**
- Modify: `EliteLeads.Core/Entities/Lead.cs`

- [ ] **Step 1: Add new properties after `IsPublic`**

Replace the `IsPublic` line and everything below up to the navigation properties in `Lead.cs`:

```csharp
    public bool? IsPublic { get; set; }

    // Contact: additional channels
    public string? MobilePhone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? TwitterHandle { get; set; }
    public string? Website { get; set; }

    // Location
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Timezone { get; set; }

    // Professional
    public string? Department { get; set; }
    public string? CompanyName { get; set; }
    public string? Industry { get; set; }

    // Qualification
    public string? LeadRating { get; set; }  // Cold | Warm | Hot
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    public string? Currency { get; set; }

    // Contact preferences
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }

    // Attribution
    public string? UTMSource { get; set; }
    public string? UTMMedium { get; set; }
    public string? UTMCampaign { get; set; }
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }
```

- [ ] **Step 2: Build to verify no compile errors**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```
git add EliteLeads.Core/Entities/Lead.cs
git commit -m "feat: add 24 enrichment fields to Lead entity"
```

---

## Task 2: Extend LeadAcquisition entity (+9 fields)

**Files:**
- Modify: `EliteLeads.Core/Entities/LeadAcquisition.cs`

- [ ] **Step 1: Add new properties after `AcquiredAt`**

After `public DateTime? AcquiredAt { get; set; }` in `LeadAcquisition.cs`, insert:

```csharp
    // Deal / Opportunity
    public decimal? EstimatedValue { get; set; }
    public string? Currency { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int? Probability { get; set; }

    // Outcome
    public DateTime? WonAt { get; set; }
    public DateTime? LostAt { get; set; }
    public string? LostReason { get; set; }

    // Follow-up tracking
    public DateTime? LastContactedAt { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
```

- [ ] **Step 2: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```
git add EliteLeads.Core/Entities/LeadAcquisition.cs
git commit -m "feat: add 9 deal/outcome/follow-up fields to LeadAcquisition entity"
```

---

## Task 3: Create LeadTag and LeadAcquisitionTag entities

**Files:**
- Create: `EliteLeads.Core/Entities/LeadTag.cs`
- Create: `EliteLeads.Core/Entities/LeadAcquisitionTag.cs`

- [ ] **Step 1: Create LeadTag entity**

```csharp
// EliteLeads.Core/Entities/LeadTag.cs
using System;
using System.Collections.Generic;

namespace EliteLeads.Domain.Entities;

public class LeadTag
{
    public long TagId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Color { get; set; }
    public long? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }

    public virtual Agency Agency { get; set; } = null!;
    public virtual ApplicationUser? CreatedByNavigation { get; set; }
    public virtual ICollection<LeadAcquisitionTag> LeadAcquisitionTags { get; set; } = new List<LeadAcquisitionTag>();
}
```

- [ ] **Step 2: Create LeadAcquisitionTag junction entity**

```csharp
// EliteLeads.Core/Entities/LeadAcquisitionTag.cs
namespace EliteLeads.Domain.Entities;

public class LeadAcquisitionTag
{
    public long AcquisitionId { get; set; }
    public long TagId { get; set; }

    public virtual LeadAcquisition Acquisition { get; set; } = null!;
    public virtual LeadTag Tag { get; set; } = null!;
}
```

- [ ] **Step 3: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```
git add EliteLeads.Core/Entities/LeadTag.cs EliteLeads.Core/Entities/LeadAcquisitionTag.cs
git commit -m "feat: add LeadTag and LeadAcquisitionTag entities"
```

---

## Task 4: DbContext — Register and configure new entities

**Files:**
- Modify: `EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs`

- [ ] **Step 1: Add DbSets after the existing `FieldMaskingConfigs` DbSet**

```csharp
        public virtual DbSet<LeadTag> LeadTags { get; set; }
        public virtual DbSet<LeadAcquisitionTag> LeadAcquisitionTags { get; set; }
```

- [ ] **Step 2: Extend the Lead entity config block (lines ~317–374)**

Inside the existing `builder.Entity<Lead>(entity => { ... })` block, after the existing property configs and before the nav configs, add:

```csharp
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
```

- [ ] **Step 3: Extend the LeadAcquisition entity config block (lines ~399–420)**

Inside the existing `builder.Entity<LeadAcquisition>(entity => { ... })` block, add after the existing `entity.HasOne(d => d.Campaign)...` block:

```csharp
                entity.Property(e => e.EstimatedValue).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Currency).HasMaxLength(10).HasDefaultValue("USD");
                entity.Property(e => e.LostReason).HasMaxLength(500);
                entity.Property(e => e.Probability);

                entity.HasIndex(e => new { e.AgencyId, e.ExpectedCloseDate }, "IX_LeadAcquisition_ExpectedCloseDate");
                entity.HasIndex(e => new { e.AgencyId, e.NextFollowUpAt }, "IX_LeadAcquisition_NextFollowUpAt");
```

- [ ] **Step 4: Add LeadTag and LeadAcquisitionTag config after LeadAcquisitionHistory block**

```csharp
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
```

- [ ] **Step 5: Add Tags navigation to LeadAcquisition entity**

In `EliteLeads.Core/Entities/LeadAcquisition.cs`, add after the existing collections:

```csharp
    public virtual ICollection<LeadAcquisitionTag> Tags { get; set; } = new List<LeadAcquisitionTag>();
```

- [ ] **Step 6: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 7: Commit**

```
git add EliteLeads.Infrastructure/Data/EliteLeadsDbContext.cs EliteLeads.Core/Entities/LeadAcquisition.cs
git commit -m "feat: configure LeadTag, LeadAcquisitionTag, and new column EF mappings"
```

---

## Task 5: EF Migration

**Files:** (generated by EF tooling)

- [ ] **Step 1: Add migration**

Run from `D:\Projects\EliteLeads`:

```
dotnet ef migrations add AddLeadDataEnrichment --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```

Expected: `Build succeeded.` followed by `Done. To undo this action, use 'ef migrations remove'`

- [ ] **Step 2: Apply migration**

```
dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```

Expected: `Done.`

- [ ] **Step 3: Commit migration files**

```
git add EliteLeads.Infrastructure/Migrations/
git commit -m "feat: EF migration AddLeadDataEnrichment — Lead (+24 cols), LeadAcquisition (+9 cols), LeadTags, LeadAcquisitionTags"
```

---

## Task 6: DTOs

**Files:**
- Modify: `EliteLeads.Application/DTOs/LeadDto.cs`
- Modify: `EliteLeads.Application/DTOs/WorkflowDto.cs`
- Modify: `EliteLeads.Application/DTOs/LeadImportDto.cs`
- Create: `EliteLeads.Application/DTOs/LeadTagDto.cs`

- [ ] **Step 1: Rewrite `LeadDto.cs` — extend all four classes**

```csharp
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class LeadResponseDto
{
    public long LeadId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Title { get; set; }
    public string? Notes { get; set; }
    public bool? IsPublic { get; set; }

    // Related data
    public long? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public long StatusId { get; set; }
    public string? StatusName { get; set; }
    public long? SourceId { get; set; }
    public string? SourceName { get; set; }
    public long OwnerId { get; set; }
    public string? OwnerName { get; set; }

    // Contact: additional channels
    public string? MobilePhone { get; set; }
    public string? LinkedInUrl { get; set; }
    public string? TwitterHandle { get; set; }
    public string? Website { get; set; }

    // Location
    public string? AddressLine1 { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? Country { get; set; }
    public string? Timezone { get; set; }

    // Professional
    public string? Department { get; set; }
    public string? Industry { get; set; }

    // Qualification
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    public string? Currency { get; set; }

    // Contact preferences
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }

    // Attribution
    public string? UTMSource { get; set; }
    public string? UTMMedium { get; set; }
    public string? UTMCampaign { get; set; }
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }

    public DateTime? CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateLeadDto
{
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Title { get; set; }

    public long? CompanyId { get; set; }
    public long? SourceId { get; set; }
    public string? Notes { get; set; }
    public bool IsPublic { get; set; }

    [MaxLength(50)]
    public string? MobilePhone { get; set; }
    [MaxLength(500)]
    public string? LinkedInUrl { get; set; }
    [MaxLength(100)]
    public string? TwitterHandle { get; set; }
    [MaxLength(500)]
    public string? Website { get; set; }
    [MaxLength(255)]
    public string? AddressLine1 { get; set; }
    [MaxLength(100)]
    public string? City { get; set; }
    [MaxLength(100)]
    public string? State { get; set; }
    [MaxLength(20)]
    public string? PostalCode { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
    [MaxLength(100)]
    public string? Timezone { get; set; }
    [MaxLength(100)]
    public string? Department { get; set; }
    [MaxLength(255)]
    public string? CompanyName { get; set; }
    [MaxLength(100)]
    public string? Industry { get; set; }
    [MaxLength(10)]
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public bool DoNotCall { get; set; }
    public bool DoNotEmail { get; set; }
    [MaxLength(100)]
    public string? UTMSource { get; set; }
    [MaxLength(100)]
    public string? UTMMedium { get; set; }
    [MaxLength(100)]
    public string? UTMCampaign { get; set; }
    [MaxLength(200)]
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }
}

public class UpdateLeadDto
{
    [MaxLength(100)]
    public string? FirstName { get; set; }
    [MaxLength(100)]
    public string? LastName { get; set; }
    [EmailAddress]
    public string? Email { get; set; }
    [MaxLength(50)]
    public string? Phone { get; set; }
    [MaxLength(100)]
    public string? Title { get; set; }
    public long? CompanyId { get; set; }
    public long? StatusId { get; set; }
    public long? SourceId { get; set; }
    public long? OwnerId { get; set; }
    public string? Notes { get; set; }
    public bool? IsPublic { get; set; }

    [MaxLength(50)]
    public string? MobilePhone { get; set; }
    [MaxLength(500)]
    public string? LinkedInUrl { get; set; }
    [MaxLength(100)]
    public string? TwitterHandle { get; set; }
    [MaxLength(500)]
    public string? Website { get; set; }
    [MaxLength(255)]
    public string? AddressLine1 { get; set; }
    [MaxLength(100)]
    public string? City { get; set; }
    [MaxLength(100)]
    public string? State { get; set; }
    [MaxLength(20)]
    public string? PostalCode { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
    [MaxLength(100)]
    public string? Timezone { get; set; }
    [MaxLength(100)]
    public string? Department { get; set; }
    [MaxLength(255)]
    public string? CompanyName { get; set; }
    [MaxLength(100)]
    public string? Industry { get; set; }
    [MaxLength(10)]
    public string? LeadRating { get; set; }
    public int? LeadScore { get; set; }
    public decimal? Budget { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public bool? DoNotCall { get; set; }
    public bool? DoNotEmail { get; set; }
    [MaxLength(100)]
    public string? UTMSource { get; set; }
    [MaxLength(100)]
    public string? UTMMedium { get; set; }
    [MaxLength(100)]
    public string? UTMCampaign { get; set; }
    [MaxLength(200)]
    public string? ReferredBy { get; set; }
    public DateTime? LastContactedAt { get; set; }
}

public class LeadSearchDto
{
    public string? Search { get; set; }
    public long? StatusId { get; set; }
    public long? OwnerId { get; set; }
    public long? CompanyId { get; set; }
    public bool? IsPublic { get; set; }
    public string? LeadRating { get; set; }
    public string? Country { get; set; }
    public string? Industry { get; set; }
    public int? MinScore { get; set; }
    public int? MaxScore { get; set; }
    public bool? DoNotCall { get; set; }
    public bool? DoNotEmail { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string SortBy { get; set; } = "CreatedAt";
    public bool SortDesc { get; set; } = true;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
```

- [ ] **Step 2: Extend `WorkflowDto.cs` — add fields to AcquiredLeadResponseDto and new UpdateAcquiredLeadDto**

In `AcquiredLeadResponseDto`, add after `AcquiredAt`:

```csharp
    public decimal? EstimatedValue { get; set; }
    public string? Currency { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int? Probability { get; set; }
    public DateTime? WonAt { get; set; }
    public DateTime? LostAt { get; set; }
    public string? LostReason { get; set; }
    public DateTime? LastContactedAt { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
    public List<LeadTagDto> Tags { get; set; } = new();
```

Then add `UpdateAcquiredLeadDto` at the end of `WorkflowDto.cs`:

```csharp
public class UpdateAcquiredLeadDto
{
    public decimal? EstimatedValue { get; set; }
    [MaxLength(10)]
    public string? Currency { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int? Probability { get; set; }
    [MaxLength(500)]
    public string? LostReason { get; set; }
    public DateTime? LastContactedAt { get; set; }
    public DateTime? NextFollowUpAt { get; set; }
}
```

Add the using at the top of `WorkflowDto.cs` if not already present:
```csharp
using System.ComponentModel.DataAnnotations;
```

- [ ] **Step 3: Create `LeadTagDto.cs`**

```csharp
// EliteLeads.Application/DTOs/LeadTagDto.cs
using System.ComponentModel.DataAnnotations;

namespace EliteLeads.Application.DTOs;

public class LeadTagDto
{
    public long TagId { get; set; }
    public long AgencyId { get; set; }
    public string Name { get; set; } = null!;
    public string? Color { get; set; }
}

public class CreateLeadTagDto
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Color { get; set; }
}

public class AssignTagsDto
{
    public long[] TagIds { get; set; } = Array.Empty<long>();
}
```

- [ ] **Step 4: Extend `LeadImportDto.cs` — add new lead fields**

Replace the class body:

```csharp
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
```

- [ ] **Step 5: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 6: Commit**

```
git add EliteLeads.Application/DTOs/
git commit -m "feat: extend Lead/Workflow DTOs + add LeadTagDto, UpdateAcquiredLeadDto"
```

---

## Task 7: LeadService — map new fields, search filters, export, import

**Files:**
- Modify: `EliteLeads.Application/Services/LeadService.cs`

- [ ] **Step 1: Replace `MapToDto` to include all new fields**

The existing `MapToDto` is at the bottom of the file. Replace it:

```csharp
    private static LeadResponseDto MapToDto(Lead l)
    {
        return new LeadResponseDto
        {
            LeadId = l.LeadId,
            FirstName = l.FirstName,
            LastName = l.LastName,
            Email = l.Email,
            Phone = l.Phone,
            Title = l.Title,
            Notes = l.Notes,
            IsPublic = l.IsPublic,
            CompanyId = l.CompanyId,
            CompanyName = l.Company?.CompanyName ?? l.CompanyName,
            StatusId = l.StatusId,
            StatusName = l.Status?.DisplayText,
            SourceId = l.SourceId,
            SourceName = l.Source?.DisplayText,
            OwnerId = l.OwnerId,
            OwnerName = l.Owner?.FullName,
            MobilePhone = l.MobilePhone,
            LinkedInUrl = l.LinkedInUrl,
            TwitterHandle = l.TwitterHandle,
            Website = l.Website,
            AddressLine1 = l.AddressLine1,
            City = l.City,
            State = l.State,
            PostalCode = l.PostalCode,
            Country = l.Country,
            Timezone = l.Timezone,
            Department = l.Department,
            Industry = l.Industry,
            LeadRating = l.LeadRating,
            LeadScore = l.LeadScore,
            Budget = l.Budget,
            Currency = l.Currency,
            DoNotCall = l.DoNotCall,
            DoNotEmail = l.DoNotEmail,
            UTMSource = l.UTMSource,
            UTMMedium = l.UTMMedium,
            UTMCampaign = l.UTMCampaign,
            ReferredBy = l.ReferredBy,
            LastContactedAt = l.LastContactedAt,
            CreatedAt = l.CreatedAt,
            UpdatedAt = l.UpdatedAt
        };
    }
```

- [ ] **Step 2: Extend `CreateAsync` — map new fields**

Inside the `new Lead { ... }` initialiser in `CreateAsync`, add after `IsDeleted = false`:

```csharp
            MobilePhone = dto.MobilePhone,
            LinkedInUrl = dto.LinkedInUrl,
            TwitterHandle = dto.TwitterHandle,
            Website = dto.Website,
            AddressLine1 = dto.AddressLine1,
            City = dto.City,
            State = dto.State,
            PostalCode = dto.PostalCode,
            Country = dto.Country,
            Timezone = dto.Timezone,
            Department = dto.Department,
            CompanyName = dto.CompanyName,
            Industry = dto.Industry,
            LeadRating = dto.LeadRating,
            LeadScore = dto.LeadScore,
            Budget = dto.Budget,
            Currency = dto.Currency,
            DoNotCall = dto.DoNotCall,
            DoNotEmail = dto.DoNotEmail,
            UTMSource = dto.UTMSource,
            UTMMedium = dto.UTMMedium,
            UTMCampaign = dto.UTMCampaign,
            ReferredBy = dto.ReferredBy,
            LastContactedAt = dto.LastContactedAt,
```

- [ ] **Step 3: Extend `UpdateAsync` — map new nullable fields**

Inside `UpdateAsync`, after `if (dto.IsPublic.HasValue) lead.IsPublic = dto.IsPublic;`, add:

```csharp
        if (dto.MobilePhone != null) lead.MobilePhone = dto.MobilePhone;
        if (dto.LinkedInUrl != null) lead.LinkedInUrl = dto.LinkedInUrl;
        if (dto.TwitterHandle != null) lead.TwitterHandle = dto.TwitterHandle;
        if (dto.Website != null) lead.Website = dto.Website;
        if (dto.AddressLine1 != null) lead.AddressLine1 = dto.AddressLine1;
        if (dto.City != null) lead.City = dto.City;
        if (dto.State != null) lead.State = dto.State;
        if (dto.PostalCode != null) lead.PostalCode = dto.PostalCode;
        if (dto.Country != null) lead.Country = dto.Country;
        if (dto.Timezone != null) lead.Timezone = dto.Timezone;
        if (dto.Department != null) lead.Department = dto.Department;
        if (dto.CompanyName != null) lead.CompanyName = dto.CompanyName;
        if (dto.Industry != null) lead.Industry = dto.Industry;
        if (dto.LeadRating != null) lead.LeadRating = dto.LeadRating;
        if (dto.LeadScore.HasValue) lead.LeadScore = dto.LeadScore;
        if (dto.Budget.HasValue) lead.Budget = dto.Budget;
        if (dto.Currency != null) lead.Currency = dto.Currency;
        if (dto.DoNotCall.HasValue) lead.DoNotCall = dto.DoNotCall.Value;
        if (dto.DoNotEmail.HasValue) lead.DoNotEmail = dto.DoNotEmail.Value;
        if (dto.UTMSource != null) lead.UTMSource = dto.UTMSource;
        if (dto.UTMMedium != null) lead.UTMMedium = dto.UTMMedium;
        if (dto.UTMCampaign != null) lead.UTMCampaign = dto.UTMCampaign;
        if (dto.ReferredBy != null) lead.ReferredBy = dto.ReferredBy;
        if (dto.LastContactedAt.HasValue) lead.LastContactedAt = dto.LastContactedAt;
```

- [ ] **Step 4: Extend `SearchLeadsAsync` — add new filter branches**

After `if (search.IsPublic.HasValue) query = query.Where(...)`, add:

```csharp
        if (!string.IsNullOrWhiteSpace(search.LeadRating))
            query = query.Where(l => l.LeadRating == search.LeadRating);

        if (!string.IsNullOrWhiteSpace(search.Country))
            query = query.Where(l => l.Country != null && l.Country.ToLower().Contains(search.Country.ToLower()));

        if (!string.IsNullOrWhiteSpace(search.Industry))
            query = query.Where(l => l.Industry != null && l.Industry.ToLower().Contains(search.Industry.ToLower()));

        if (search.MinScore.HasValue)
            query = query.Where(l => l.LeadScore >= search.MinScore.Value);

        if (search.MaxScore.HasValue)
            query = query.Where(l => l.LeadScore <= search.MaxScore.Value);

        if (search.DoNotCall.HasValue)
            query = query.Where(l => l.DoNotCall == search.DoNotCall.Value);

        if (search.DoNotEmail.HasValue)
            query = query.Where(l => l.DoNotEmail == search.DoNotEmail.Value);
```

- [ ] **Step 5: Extend `GenerateImportTemplate` — new columns**

Replace the `headers` array in `GenerateImportTemplate`:

```csharp
        string[] headers = {
            "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
            "Department", "Company Name", "Industry", "Website",
            "City", "State", "Postal Code", "Country",
            "LinkedIn URL", "Lead Rating", "Lead Score", "Budget",
            "Do Not Call", "Do Not Email",
            "UTM Source", "UTM Medium", "UTM Campaign", "Referred By",
            "Annual Revenue"
        };
```

Replace the color logic (currently `i < 5` = blue, rest = bisque) with:

```csharp
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = worksheet.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Fill.BackgroundColor = (i < 6) ? XLColor.AliceBlue : XLColor.Bisque;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }
```

- [ ] **Step 6: Extend `ImportLeadsFromExcelAsync` — read new columns**

The current import reads cells 1–10. After the `lead` initializer in the foreach loop, update it to also map new fields (column positions match the new template headers above):

```csharp
                var lead = new Lead
                {
                    FirstName = row.Cell(1).GetValue<string>(),
                    LastName = row.Cell(2).GetValue<string>(),
                    Email = row.Cell(3).GetValue<string>(),
                    Phone = row.Cell(4).GetValue<string>(),
                    MobilePhone = row.Cell(5).GetValue<string>(),
                    Title = row.Cell(6).GetValue<string>(),
                    Department = row.Cell(7).GetValue<string>(),
                    CompanyName = row.Cell(8).GetValue<string>(),
                    Industry = row.Cell(9).GetValue<string>(),
                    Website = row.Cell(10).GetValue<string>(),
                    City = row.Cell(11).GetValue<string>(),
                    State = row.Cell(12).GetValue<string>(),
                    PostalCode = row.Cell(13).GetValue<string>(),
                    Country = row.Cell(14).GetValue<string>(),
                    LinkedInUrl = row.Cell(15).GetValue<string>(),
                    LeadRating = row.Cell(16).GetValue<string>(),
                    LeadScore = row.Cell(17).GetValue<int?>(),
                    Budget = row.Cell(18).GetValue<decimal?>(),
                    DoNotCall = row.Cell(19).GetValue<string>().Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    DoNotEmail = row.Cell(20).GetValue<string>().Trim().Equals("yes", StringComparison.OrdinalIgnoreCase),
                    UTMSource = row.Cell(21).GetValue<string>(),
                    UTMMedium = row.Cell(22).GetValue<string>(),
                    UTMCampaign = row.Cell(23).GetValue<string>(),
                    ReferredBy = row.Cell(24).GetValue<string>(),
                    StatusId = 1,
                    OwnerId = currentUserId,
                    AgencyId = agencyId,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow,
                    IsPublic = false
                };
```

Also update the Company creation block: the company name should now come from row.Cell(8) (was row.Cell(6)), Industry from row.Cell(9) (was row.Cell(7)), Website from row.Cell(10) (was row.Cell(8)), AnnualRevenue from row.Cell(25) (was row.Cell(9)), City from row.Cell(11) (was row.Cell(10)):

```csharp
                string companyName = row.Cell(8).GetValue<string>();
                if (string.IsNullOrWhiteSpace(companyName)) continue;

                var company = await _context.Companies
                    .FirstOrDefaultAsync(c => c.CompanyName == companyName && c.IsDeleted != true);

                if (company == null)
                {
                    company = new Company
                    {
                        CompanyName = companyName,
                        Industry = row.Cell(9).GetValue<string>(),
                        Website = row.Cell(10).GetValue<string>(),
                        City = row.Cell(11).GetValue<string>(),
                        AnnualRevenue = row.Cell(25).GetValue<decimal?>(),
                        CreatedBy = currentUserId,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.Companies.Add(company);
                    await _context.SaveChangesAsync();
                }
```

- [ ] **Step 7: Extend `ExportLeadsToExcelAsync` — add new columns**

Replace the `headers` array and the row-writing loop:

```csharp
        string[] headers = {
            "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
            "Department", "Company", "Industry", "City", "State", "Country",
            "Lead Rating", "Lead Score", "Budget", "Currency",
            "Do Not Call", "Do Not Email",
            "Status", "Source", "Owner", "Created"
        };

        // ... (header styling loop unchanged) ...

        for (int r = 0; r < leads.Count; r++)
        {
            var l = leads[r];
            ws.Cell(r + 2, 1).Value = l.FirstName;
            ws.Cell(r + 2, 2).Value = l.LastName;
            ws.Cell(r + 2, 3).Value = l.Email;
            ws.Cell(r + 2, 4).Value = l.Phone;
            ws.Cell(r + 2, 5).Value = l.MobilePhone;
            ws.Cell(r + 2, 6).Value = l.Title;
            ws.Cell(r + 2, 7).Value = l.Department;
            ws.Cell(r + 2, 8).Value = l.Company?.CompanyName ?? l.CompanyName;
            ws.Cell(r + 2, 9).Value = l.Industry;
            ws.Cell(r + 2, 10).Value = l.City;
            ws.Cell(r + 2, 11).Value = l.State;
            ws.Cell(r + 2, 12).Value = l.Country;
            ws.Cell(r + 2, 13).Value = l.LeadRating;
            ws.Cell(r + 2, 14).Value = l.LeadScore;
            ws.Cell(r + 2, 15).Value = l.Budget;
            ws.Cell(r + 2, 16).Value = l.Currency;
            ws.Cell(r + 2, 17).Value = l.DoNotCall ? "Yes" : "No";
            ws.Cell(r + 2, 18).Value = l.DoNotEmail ? "Yes" : "No";
            ws.Cell(r + 2, 19).Value = l.Status?.DisplayText;
            ws.Cell(r + 2, 20).Value = l.Source?.DisplayText;
            ws.Cell(r + 2, 21).Value = l.Owner?.FullName;
            ws.Cell(r + 2, 22).Value = l.CreatedAt?.ToString("yyyy-MM-dd");
        }
```

- [ ] **Step 8: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 9: Commit**

```
git add EliteLeads.Application/Services/LeadService.cs
git commit -m "feat: map 24 new Lead fields in create/update/search/export/import"
```

---

## Task 8: LeadWorkflowService — WonAt/LostAt + UpdateAcquiredLeadAsync + interface

**Files:**
- Modify: `EliteLeads.Application/Services/LeadWorkflowService.cs`
- Modify: `EliteLeads.Application/Interfaces/ILeadWorkflowService.cs`

- [ ] **Step 1: Extend `MoveToStageAsync` — auto-set WonAt/LostAt**

After `acquisition.PipelineStageId = stageId;` in `MoveToStageAsync`, add:

```csharp
        if (newStage.IsWon && !acquisition.WonAt.HasValue)
            acquisition.WonAt = DateTime.UtcNow;
        else if (newStage.IsLost && !acquisition.LostAt.HasValue)
            acquisition.LostAt = DateTime.UtcNow;
```

- [ ] **Step 2: Add `UpdateAcquiredLeadAsync` method**

Add this method after `MoveToStageAsync`:

```csharp
    public async Task<ApiResponse<AcquiredLeadResponseDto>> UpdateAcquiredLeadAsync(
        long acquisitionId, UpdateAcquiredLeadDto dto, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (!CanAccess(acquisition, userId, user?.AgencyId))
            return ApiResponse<AcquiredLeadResponseDto>.Fail("Acquired lead not found.");

        if (dto.EstimatedValue.HasValue) acquisition.EstimatedValue = dto.EstimatedValue;
        if (dto.Currency != null) acquisition.Currency = dto.Currency;
        if (dto.ExpectedCloseDate.HasValue) acquisition.ExpectedCloseDate = dto.ExpectedCloseDate;
        if (dto.Probability.HasValue) acquisition.Probability = dto.Probability;
        if (dto.LostReason != null) acquisition.LostReason = dto.LostReason;
        if (dto.LastContactedAt.HasValue) acquisition.LastContactedAt = dto.LastContactedAt;
        if (dto.NextFollowUpAt.HasValue) acquisition.NextFollowUpAt = dto.NextFollowUpAt;

        acquisition.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var updated = await _context.LeadAcquisitions
            .Include(a => a.Owner)
            .Include(a => a.PipelineStage)
            .Include(a => a.Tags).ThenInclude(t => t.Tag)
            .AsNoTracking()
            .FirstAsync(a => a.AcquisitionId == acquisitionId);

        return ApiResponse<AcquiredLeadResponseDto>.Ok(MapToDto(updated));
    }
```

- [ ] **Step 3: Extend `MapToDto` in LeadWorkflowService to include new fields and Tags**

Replace the existing `MapToDto` static method:

```csharp
    private static AcquiredLeadResponseDto MapToDto(LeadAcquisition a) => new()
    {
        AcquisitionId = a.AcquisitionId,
        LeadId = a.LeadId,
        FirstName = a.FirstName,
        LastName = a.LastName,
        Email = a.Email,
        Phone = a.Phone,
        Title = a.Title,
        OwnerId = a.OwnerId,
        OwnerName = a.Owner?.FullName,
        AgencyId = a.AgencyId,
        PipelineStageId = a.PipelineStageId,
        PipelineStageName = a.PipelineStage?.StageName,
        CampaignId = a.CampaignId,
        AcquiredAt = a.AcquiredAt,
        EstimatedValue = a.EstimatedValue,
        Currency = a.Currency,
        ExpectedCloseDate = a.ExpectedCloseDate,
        Probability = a.Probability,
        WonAt = a.WonAt,
        LostAt = a.LostAt,
        LostReason = a.LostReason,
        LastContactedAt = a.LastContactedAt,
        NextFollowUpAt = a.NextFollowUpAt,
        Tags = a.Tags.Select(t => new LeadTagDto
        {
            TagId = t.TagId,
            AgencyId = t.Tag.AgencyId,
            Name = t.Tag.Name,
            Color = t.Tag.Color
        }).ToList()
    };
```

Add `using EliteLeads.Application.DTOs;` at the top if not already present (it should be).

- [ ] **Step 4: Update `GetAcquiredLeadByIdAsync` and `GetAcquiredLeadsAsync` to include Tags**

In `GetAcquiredLeadByIdAsync`, change the Include chain to add:
```csharp
        var acquisition = await _context.LeadAcquisitions
            .Include(a => a.Owner)
            .Include(a => a.PipelineStage)
            .Include(a => a.Tags).ThenInclude(t => t.Tag)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);
```

In `GetAcquiredLeadsAsync`, change the query's Include chain:
```csharp
        var query = user.AgencyId.HasValue
            ? _context.LeadAcquisitions
                .Include(a => a.Owner)
                .Include(a => a.PipelineStage)
                .Include(a => a.Tags).ThenInclude(t => t.Tag)
                .Where(a => a.AgencyId == user.AgencyId && a.IsDeleted != true)
                .AsNoTracking()
            : _context.LeadAcquisitions
                .Include(a => a.Owner)
                .Include(a => a.PipelineStage)
                .Include(a => a.Tags).ThenInclude(t => t.Tag)
                .Where(a => a.OwnerId == userId && a.IsDeleted != true)
                .AsNoTracking();
```

- [ ] **Step 5: Add `UpdateAcquiredLeadAsync` to interface**

In `ILeadWorkflowService.cs`, add after `MoveToStageAsync`:

```csharp
    Task<ApiResponse<AcquiredLeadResponseDto>> UpdateAcquiredLeadAsync(long acquisitionId, UpdateAcquiredLeadDto dto, long userId);
```

- [ ] **Step 6: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 7: Commit**

```
git add EliteLeads.Application/Services/LeadWorkflowService.cs EliteLeads.Application/Interfaces/ILeadWorkflowService.cs
git commit -m "feat: WonAt/LostAt on stage move, UpdateAcquiredLeadAsync, Tags in AcquiredLeadResponseDto"
```

---

## Task 9: LeadTagService + interface

**Files:**
- Create: `EliteLeads.Application/Interfaces/ILeadTagService.cs`
- Create: `EliteLeads.Application/Services/LeadTagService.cs`

- [ ] **Step 1: Create interface**

```csharp
// EliteLeads.Application/Interfaces/ILeadTagService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Models;

namespace EliteLeads.Application.Interfaces;

public interface ILeadTagService
{
    Task<ApiResponse<List<LeadTagDto>>> GetTagsAsync(long agencyId);
    Task<ApiResponse<LeadTagDto>> CreateTagAsync(long agencyId, CreateLeadTagDto dto, long userId);
    Task<ApiResponse> DeleteTagAsync(long agencyId, long tagId);
    Task<ApiResponse<List<LeadTagDto>>> GetAcquisitionTagsAsync(long acquisitionId, long userId);
    Task<ApiResponse> AssignTagsAsync(long acquisitionId, AssignTagsDto dto, long userId);
}
```

- [ ] **Step 2: Create service**

```csharp
// EliteLeads.Application/Services/LeadTagService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class LeadTagService : ILeadTagService
{
    private readonly EliteLeadsDbContext _context;

    public LeadTagService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public async Task<ApiResponse<List<LeadTagDto>>> GetTagsAsync(long agencyId)
    {
        var tags = await _context.LeadTags
            .Where(t => t.AgencyId == agencyId)
            .OrderBy(t => t.Name)
            .AsNoTracking()
            .Select(t => new LeadTagDto { TagId = t.TagId, AgencyId = t.AgencyId, Name = t.Name, Color = t.Color })
            .ToListAsync();

        return ApiResponse<List<LeadTagDto>>.Ok(tags);
    }

    public async Task<ApiResponse<LeadTagDto>> CreateTagAsync(long agencyId, CreateLeadTagDto dto, long userId)
    {
        var exists = await _context.LeadTags
            .AnyAsync(t => t.AgencyId == agencyId && t.Name == dto.Name);

        if (exists)
            return ApiResponse<LeadTagDto>.Fail($"Tag '{dto.Name}' already exists for this agency.");

        var tag = new LeadTag
        {
            AgencyId = agencyId,
            Name = dto.Name,
            Color = dto.Color,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.LeadTags.Add(tag);
        await _context.SaveChangesAsync();

        return ApiResponse<LeadTagDto>.Ok(new LeadTagDto
        {
            TagId = tag.TagId,
            AgencyId = tag.AgencyId,
            Name = tag.Name,
            Color = tag.Color
        });
    }

    public async Task<ApiResponse> DeleteTagAsync(long agencyId, long tagId)
    {
        var tag = await _context.LeadTags
            .FirstOrDefaultAsync(t => t.TagId == tagId && t.AgencyId == agencyId);

        if (tag == null)
            return ApiResponse.Fail("Tag not found.");

        _context.LeadTags.Remove(tag);
        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Tag deleted.");
    }

    public async Task<ApiResponse<List<LeadTagDto>>> GetAcquisitionTagsAsync(long acquisitionId, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse<List<LeadTagDto>>.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (acquisition.OwnerId != userId && !(user?.AgencyId.HasValue == true && acquisition.AgencyId == user.AgencyId))
            return ApiResponse<List<LeadTagDto>>.Fail("Acquired lead not found.");

        var tags = await _context.LeadAcquisitionTags
            .Include(at => at.Tag)
            .Where(at => at.AcquisitionId == acquisitionId)
            .AsNoTracking()
            .Select(at => new LeadTagDto { TagId = at.Tag.TagId, AgencyId = at.Tag.AgencyId, Name = at.Tag.Name, Color = at.Tag.Color })
            .ToListAsync();

        return ApiResponse<List<LeadTagDto>>.Ok(tags);
    }

    public async Task<ApiResponse> AssignTagsAsync(long acquisitionId, AssignTagsDto dto, long userId)
    {
        var acquisition = await _context.LeadAcquisitions
            .FirstOrDefaultAsync(a => a.AcquisitionId == acquisitionId && a.IsDeleted != true);

        if (acquisition == null)
            return ApiResponse.Fail("Acquired lead not found.");

        var user = await _context.Users.FindAsync(userId);
        if (acquisition.OwnerId != userId && !(user?.AgencyId.HasValue == true && acquisition.AgencyId == user.AgencyId))
            return ApiResponse.Fail("Acquired lead not found.");

        var existing = await _context.LeadAcquisitionTags
            .Where(at => at.AcquisitionId == acquisitionId)
            .ToListAsync();

        _context.LeadAcquisitionTags.RemoveRange(existing);

        foreach (var tagId in dto.TagIds.Distinct())
        {
            _context.LeadAcquisitionTags.Add(new LeadAcquisitionTag
            {
                AcquisitionId = acquisitionId,
                TagId = tagId
            });
        }

        await _context.SaveChangesAsync();
        return ApiResponse.Ok("Tags updated.");
    }
}
```

- [ ] **Step 3: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```
git add EliteLeads.Application/Interfaces/ILeadTagService.cs EliteLeads.Application/Services/LeadTagService.cs
git commit -m "feat: LeadTagService — agency tag CRUD + assign tags to acquired leads"
```

---

## Task 10: API — LeadTagsController + WorkflowController + DI

**Files:**
- Create: `EliteLeads.API/Controllers/LeadTagsController.cs`
- Modify: `EliteLeads.API/Controllers/WorkflowController.cs`
- Modify: `EliteLeads.API/Program.cs`

- [ ] **Step 1: Create `LeadTagsController.cs`**

```csharp
// EliteLeads.API/Controllers/LeadTagsController.cs
using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/lead-tags")]
[Authorize]
public class LeadTagsController : ControllerBase
{
    private readonly ILeadTagService _tagService;

    public LeadTagsController(ILeadTagService tagService)
    {
        _tagService = tagService;
    }

    [HttpGet]
    public async Task<IActionResult> GetTags()
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.GetTagsAsync(agencyId.Value);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> CreateTag([FromBody] CreateLeadTagDto dto)
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.CreateTagAsync(agencyId.Value, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteTag(long id)
    {
        var agencyId = GetAgencyId();
        if (agencyId == null) return Forbid();
        var result = await _tagService.DeleteTagAsync(agencyId.Value, id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    private long GetCurrentUserId() =>
        long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private long? GetAgencyId()
    {
        var claim = User.FindFirstValue("AgencyId");
        return claim != null && long.TryParse(claim, out var id) ? id : null;
    }
}
```

- [ ] **Step 2: Add tag endpoints to `WorkflowController.cs`**

Add these two endpoints after the existing task endpoints, before the `GetCurrentUserId` helper:

```csharp
    // ── Acquired lead tags ────────────────────────────────────────────────────

    [HttpGet("acquired-leads/{id:long}/tags")]
    public async Task<IActionResult> GetAcquisitionTags(long id,
        [FromServices] ILeadTagService tagService)
    {
        var result = await tagService.GetAcquisitionTagsAsync(id, GetCurrentUserId());
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("acquired-leads/{id:long}/tags")]
    public async Task<IActionResult> AssignTags(long id, [FromBody] AssignTagsDto dto,
        [FromServices] ILeadTagService tagService)
    {
        var result = await tagService.AssignTagsAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // ── Acquired lead deal fields ─────────────────────────────────────────────

    [HttpPut("acquired-leads/{id:long}")]
    public async Task<IActionResult> UpdateAcquiredLead(long id, [FromBody] UpdateAcquiredLeadDto dto)
    {
        var result = await _workflow.UpdateAcquiredLeadAsync(id, dto, GetCurrentUserId());
        return result.Success ? Ok(result) : BadRequest(result);
    }
```

- [ ] **Step 3: Register `LeadTagService` in `Program.cs`**

After line 180 (`builder.Services.AddScoped<ILeadTaggingService, LeadTaggingService>();`), add:

```csharp
builder.Services.AddScoped<ILeadTagService, LeadTagService>();
```

- [ ] **Step 4: Build**

```
dotnet build EliteLeads.API --no-restore -q
```

Expected: `Build succeeded.`

- [ ] **Step 5: Commit**

```
git add EliteLeads.API/Controllers/LeadTagsController.cs EliteLeads.API/Controllers/WorkflowController.cs EliteLeads.API/Program.cs
git commit -m "feat: LeadTagsController, tag endpoints on WorkflowController, register LeadTagService"
```

---

## Task 11: Angular models

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/core/models/lead.model.ts`
- Modify: `frontend/eliteleads-ui/src/app/core/models/workflow.model.ts`
- Create: `frontend/eliteleads-ui/src/app/core/models/lead-tag.model.ts`

- [ ] **Step 1: Rewrite `lead.model.ts`**

```typescript
export interface Lead {
  leadId: number;
  firstName: string;
  lastName: string;
  email?: string;
  phone?: string;
  title?: string;
  notes?: string;
  isPublic?: boolean;
  companyId?: number;
  companyName?: string;
  statusId: number;
  statusName?: string;
  sourceId?: number;
  sourceName?: string;
  ownerId: number;
  ownerName?: string;
  // Contact: additional channels
  mobilePhone?: string;
  linkedInUrl?: string;
  twitterHandle?: string;
  website?: string;
  // Location
  addressLine1?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  timezone?: string;
  // Professional
  department?: string;
  industry?: string;
  // Qualification
  leadRating?: 'Cold' | 'Warm' | 'Hot';
  leadScore?: number;
  budget?: number;
  currency?: string;
  // Contact preferences
  doNotCall: boolean;
  doNotEmail: boolean;
  // Attribution
  utmSource?: string;
  utmMedium?: string;
  utmCampaign?: string;
  referredBy?: string;
  lastContactedAt?: string;
  createdAt?: string;
  updatedAt?: string;
}

export interface CreateLeadRequest {
  firstName: string;
  lastName: string;
  email?: string;
  phone?: string;
  title?: string;
  companyId?: number;
  sourceId?: number;
  notes?: string;
  isPublic: boolean;
  mobilePhone?: string;
  linkedInUrl?: string;
  department?: string;
  companyName?: string;
  industry?: string;
  city?: string;
  country?: string;
  leadRating?: string;
  doNotCall?: boolean;
  doNotEmail?: boolean;
}

export interface UpdateLeadRequest {
  firstName?: string;
  lastName?: string;
  email?: string;
  phone?: string;
  title?: string;
  companyId?: number;
  statusId?: number;
  sourceId?: number;
  ownerId?: number;
  notes?: string;
  isPublic?: boolean;
  mobilePhone?: string;
  linkedInUrl?: string;
  twitterHandle?: string;
  website?: string;
  addressLine1?: string;
  city?: string;
  state?: string;
  postalCode?: string;
  country?: string;
  timezone?: string;
  department?: string;
  companyName?: string;
  industry?: string;
  leadRating?: string;
  leadScore?: number;
  budget?: number;
  currency?: string;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  utmSource?: string;
  utmMedium?: string;
  utmCampaign?: string;
  referredBy?: string;
  lastContactedAt?: string;
}

export interface LeadSearchParams {
  search?: string;
  statusId?: number;
  ownerId?: number;
  companyId?: number;
  isPublic?: boolean;
  leadRating?: string;
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
  doNotCall?: boolean;
  doNotEmail?: boolean;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDesc?: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface LeadStatus {
  statusId: number;
  statusName: string;
  description?: string;
}

export interface LeadSource {
  sourceId: number;
  sourceName: string;
  description?: string;
}

export interface ImportResult {
  successCount: number;
  errors: string[];
}
```

- [ ] **Step 2: Extend `workflow.model.ts` — add new fields to AcquiredLeadResponseDto + new UpdateAcquiredLeadDto**

In `AcquiredLeadResponseDto`, add after `acquiredAt`:

```typescript
  estimatedValue?: number;
  currency?: string;
  expectedCloseDate?: string;
  probability?: number;
  wonAt?: string;
  lostAt?: string;
  lostReason?: string;
  lastContactedAt?: string;
  nextFollowUpAt?: string;
  tags: LeadTagModel[];
```

Add import at top of the file:
```typescript
import { LeadTagModel } from './lead-tag.model';
```

Add new interface at end of `workflow.model.ts`:
```typescript
export interface UpdateAcquiredLeadDto {
  estimatedValue?: number;
  currency?: string;
  expectedCloseDate?: string;
  probability?: number;
  lostReason?: string;
  lastContactedAt?: string;
  nextFollowUpAt?: string;
}
```

- [ ] **Step 3: Create `lead-tag.model.ts`**

```typescript
// frontend/eliteleads-ui/src/app/core/models/lead-tag.model.ts
export interface LeadTagModel {
  tagId: number;
  agencyId: number;
  name: string;
  color?: string;
}

export interface CreateLeadTagDto {
  name: string;
  color?: string;
}

export interface AssignTagsDto {
  tagIds: number[];
}
```

- [ ] **Step 4: Commit**

```
git add frontend/eliteleads-ui/src/app/core/models/
git commit -m "feat: extend Angular lead/workflow models + new lead-tag model"
```

---

## Task 12: Angular WorkflowService — new API methods

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/core/services/workflow.service.ts`

- [ ] **Step 1: Add imports and new methods**

At the top, add the new models to the existing import:

```typescript
import {
  AcquiredLeadResponseDto,
  PipelineStageResponseDto,
  MoveStageDto,
  TaskResponseDto,
  CreateTaskDto,
  UpdateTaskDto,
  ActivityResponseDto,
  UpdateAcquiredLeadDto,
} from '../models/workflow.model';
import { LeadTagModel, CreateLeadTagDto, AssignTagsDto } from '../models/lead-tag.model';
```

Add these methods to the `WorkflowService` class:

```typescript
  updateAcquiredLead(acquisitionId: number, dto: UpdateAcquiredLeadDto): Observable<ApiResponse<AcquiredLeadResponseDto>> {
    return this.http.put<ApiResponse<AcquiredLeadResponseDto>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}`,
      dto
    );
  }

  getAcquisitionTags(acquisitionId: number): Observable<ApiResponse<LeadTagModel[]>> {
    return this.http.get<ApiResponse<LeadTagModel[]>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tags`
    );
  }

  assignTags(acquisitionId: number, dto: AssignTagsDto): Observable<ApiResponse<void>> {
    return this.http.post<ApiResponse<void>>(
      `${this.apiUrl}/acquired-leads/${acquisitionId}/tags`,
      dto
    );
  }
```

Also add a `LeadTagService` in Angular. Create it:

```typescript
// frontend/eliteleads-ui/src/app/core/services/lead-tag.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { LeadTagModel, CreateLeadTagDto } from '../models/lead-tag.model';

@Injectable({ providedIn: 'root' })
export class LeadTagService {
  private readonly apiUrl = `${environment.apiUrl}/lead-tags`;

  constructor(private http: HttpClient) {}

  getTags(): Observable<ApiResponse<LeadTagModel[]>> {
    return this.http.get<ApiResponse<LeadTagModel[]>>(this.apiUrl);
  }

  createTag(dto: CreateLeadTagDto): Observable<ApiResponse<LeadTagModel>> {
    return this.http.post<ApiResponse<LeadTagModel>>(this.apiUrl, dto);
  }

  deleteTag(tagId: number): Observable<ApiResponse<void>> {
    return this.http.delete<ApiResponse<void>>(`${this.apiUrl}/${tagId}`);
  }
}
```

- [ ] **Step 2: Commit**

```
git add frontend/eliteleads-ui/src/app/core/services/
git commit -m "feat: Angular WorkflowService new methods + LeadTagService"
```

---

## Task 13: Angular lead-detail — restructure Overview + Deal Info + Tags

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/lead-detail.component.html`

- [ ] **Step 1: Update `lead-detail.component.ts`**

Add imports:

```typescript
import { PanelModule } from 'primeng/panel';
import { ChipModule } from 'primeng/chip';
import { MultiSelectModule } from 'primeng/multiselect';
import { LeadTagService } from '../../../../core/services/lead-tag.service';
import { UpdateAcquiredLeadDto } from '../../../../core/models/workflow.model';
import { LeadTagModel, AssignTagsDto } from '../../../../core/models/lead-tag.model';
```

Add `PanelModule`, `ChipModule`, `MultiSelectModule` to the `imports` array.

Add `LeadTagService` to constructor injection:

```typescript
  constructor(
    private route: ActivatedRoute,
    private workflowService: WorkflowService,
    private userService: UserService,
    private messageService: MessageService,
    private confirmationService: ConfirmationService,
    private location: Location,
    private tagService: LeadTagService
  ) {}
```

Add these properties to the component class:

```typescript
  allAgencyTags: LeadTagModel[] = [];
  selectedTagIds: number[] = [];
  savingDeal = false;

  dealForm: UpdateAcquiredLeadDto = {};
```

Add `loadTags()` method and wire it in `ngOnInit` after the lead loads:

```typescript
  loadTags(): void {
    this.tagService.getTags().subscribe({
      next: (res) => { this.allAgencyTags = res.data || []; }
    });
  }

  saveDealInfo(): void {
    if (!this.lead) return;
    this.savingDeal = true;
    this.workflowService.updateAcquiredLead(this.lead.acquisitionId, this.dealForm).subscribe({
      next: () => {
        this.savingDeal = false;
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Deal info updated' });
      },
      error: () => {
        this.savingDeal = false;
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to save' });
      }
    });
  }

  saveTags(): void {
    if (!this.lead) return;
    const dto: AssignTagsDto = { tagIds: this.selectedTagIds };
    this.workflowService.assignTags(this.lead.acquisitionId, dto).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Saved', detail: 'Tags updated' });
      },
      error: () => {
        this.messageService.add({ severity: 'error', summary: 'Error', detail: 'Failed to update tags' });
      }
    });
  }

  getTagColor(tag: LeadTagModel): string {
    return tag.color || '#6366f1';
  }
```

In `ngOnInit`, after the lead loads, call `this.loadTags()` and populate `dealForm` and `selectedTagIds`:

```typescript
  private loadLead(id: number): void {
    this.loadingLead = true;
    this.workflowService.getAcquiredLead(id).subscribe({
      next: (res) => {
        this.lead = res.data || null;
        if (this.lead) {
          this.dealForm = {
            estimatedValue: this.lead.estimatedValue,
            currency: this.lead.currency,
            expectedCloseDate: this.lead.expectedCloseDate,
            probability: this.lead.probability,
            lostReason: this.lead.lostReason,
            lastContactedAt: this.lead.lastContactedAt,
            nextFollowUpAt: this.lead.nextFollowUpAt,
          };
          this.selectedTagIds = (this.lead.tags || []).map(t => t.tagId);
        }
        this.loadingLead = false;
        this.loadTags();
      },
      error: () => { this.loadingLead = false; }
    });
  }
```

- [ ] **Step 2: Update `lead-detail.component.html` — replace the Overview tab panel**

Replace the entire `<p-tabpanel header="Overview" [value]="0">` block with:

```html
<p-tabpanel header="Overview" [value]="0">

  <!-- Contact Info -->
  <p-panel header="Contact Info" [toggleable]="true" styleClass="mb-3">
    <div class="overview-grid">
      <div class="overview-field">
        <span class="field-label">Email</span>
        <span class="field-value">{{ lead.email || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Phone</span>
        <span class="field-value">{{ lead.phone || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Mobile</span>
        <span class="field-value">{{ lead.mobilePhone || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Title</span>
        <span class="field-value">{{ lead.title || '—' }}</span>
      </div>
      @if (lead.linkedInUrl) {
        <div class="overview-field">
          <span class="field-label">LinkedIn</span>
          <a [href]="lead.linkedInUrl" target="_blank" class="field-value link">{{ lead.linkedInUrl }}</a>
        </div>
      }
      @if (lead.twitterHandle) {
        <div class="overview-field">
          <span class="field-label">Twitter</span>
          <span class="field-value">@{{ lead.twitterHandle }}</span>
        </div>
      }
      @if (lead.website) {
        <div class="overview-field">
          <span class="field-label">Website</span>
          <a [href]="lead.website" target="_blank" class="field-value link">{{ lead.website }}</a>
        </div>
      }
      @if (lead.doNotCall || lead.doNotEmail) {
        <div class="overview-field">
          <span class="field-label">Opt-outs</span>
          <span class="field-value">
            @if (lead.doNotCall) { <p-tag value="Do Not Call" severity="danger" styleClass="mr-1" /> }
            @if (lead.doNotEmail) { <p-tag value="Do Not Email" severity="danger" /> }
          </span>
        </div>
      }
    </div>
  </p-panel>

  <!-- Location -->
  <p-panel header="Location" [toggleable]="true" [collapsed]="true" styleClass="mb-3">
    <div class="overview-grid">
      <div class="overview-field">
        <span class="field-label">Address</span>
        <span class="field-value">{{ lead.addressLine1 || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">City</span>
        <span class="field-value">{{ lead.city || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">State</span>
        <span class="field-value">{{ lead.state || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Postal Code</span>
        <span class="field-value">{{ lead.postalCode || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Country</span>
        <span class="field-value">{{ lead.country || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Timezone</span>
        <span class="field-value">{{ lead.timezone || '—' }}</span>
      </div>
    </div>
  </p-panel>

  <!-- Company & Professional -->
  <p-panel header="Company & Professional" [toggleable]="true" [collapsed]="true" styleClass="mb-3">
    <div class="overview-grid">
      <div class="overview-field">
        <span class="field-label">Company</span>
        <span class="field-value">{{ lead.companyName || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Industry</span>
        <span class="field-value">{{ lead.industry || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Department</span>
        <span class="field-value">{{ lead.department || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Rating</span>
        <span class="field-value">
          @if (lead.leadRating) {
            <p-tag [value]="lead.leadRating"
              [severity]="lead.leadRating === 'Hot' ? 'danger' : lead.leadRating === 'Warm' ? 'warn' : 'info'" />
          } @else { — }
        </span>
      </div>
      <div class="overview-field">
        <span class="field-label">Lead Score</span>
        <span class="field-value">{{ lead.leadScore ?? '—' }}</span>
      </div>
    </div>
  </p-panel>

  <!-- Qualification & Attribution -->
  <p-panel header="Qualification & Attribution" [toggleable]="true" [collapsed]="true" styleClass="mb-3">
    <div class="overview-grid">
      <div class="overview-field">
        <span class="field-label">Budget</span>
        <span class="field-value">{{ lead.budget != null ? (lead.budget | number:'1.2-2') + ' ' + (lead.currency || 'USD') : '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Referred By</span>
        <span class="field-value">{{ lead.referredBy || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">UTM Source</span>
        <span class="field-value">{{ lead.utmSource || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">UTM Medium</span>
        <span class="field-value">{{ lead.utmMedium || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">UTM Campaign</span>
        <span class="field-value">{{ lead.utmCampaign || '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Last Contacted</span>
        <span class="field-value">{{ lead.lastContactedAt ? (lead.lastContactedAt | date:'mediumDate') : '—' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Pipeline Stage</span>
        <span class="field-value">{{ lead.pipelineStageName || 'Unassigned' }}</span>
      </div>
      <div class="overview-field">
        <span class="field-label">Acquired</span>
        <span class="field-value">{{ lead.acquiredAt | date:'medium' }}</span>
      </div>
    </div>
  </p-panel>

  <!-- Deal Info -->
  <p-panel header="Deal Info" [toggleable]="true" [collapsed]="true" styleClass="mb-3">
    <div class="overview-grid">
      <div class="overview-field">
        <span class="field-label">Estimated Value</span>
        <input type="number" pInputText [(ngModel)]="dealForm.estimatedValue" class="w-full" />
      </div>
      <div class="overview-field">
        <span class="field-label">Currency</span>
        <input type="text" pInputText [(ngModel)]="dealForm.currency" placeholder="USD" class="w-full" />
      </div>
      <div class="overview-field">
        <span class="field-label">Expected Close Date</span>
        <p-datepicker [(ngModel)]="dealForm.expectedCloseDate" styleClass="w-full" dateFormat="mm/dd/yy" />
      </div>
      <div class="overview-field">
        <span class="field-label">Probability (%)</span>
        <input type="number" pInputText [(ngModel)]="dealForm.probability" min="0" max="100" class="w-full" />
      </div>
      @if (lead.lostAt) {
        <div class="overview-field">
          <span class="field-label">Lost Reason</span>
          <input type="text" pInputText [(ngModel)]="dealForm.lostReason" class="w-full" />
        </div>
      }
      <div class="overview-field">
        <span class="field-label">Last Contacted</span>
        <p-datepicker [(ngModel)]="dealForm.lastContactedAt" styleClass="w-full" dateFormat="mm/dd/yy" />
      </div>
      <div class="overview-field">
        <span class="field-label">Next Follow-up</span>
        <p-datepicker [(ngModel)]="dealForm.nextFollowUpAt" styleClass="w-full" dateFormat="mm/dd/yy" />
      </div>
    </div>
    <div class="mt-3">
      <p-button label="Save Deal Info" icon="pi pi-save" (onClick)="saveDealInfo()" [loading]="savingDeal" />
    </div>
  </p-panel>

  <!-- Tags -->
  <p-panel header="Tags" [toggleable]="true" [collapsed]="true">
    <div class="tags-row">
      @for (tag of lead.tags; track tag.tagId) {
        <p-chip [label]="tag.name"
          [style]="{ 'background-color': tag.color || '#6366f1', color: '#fff' }" />
      }
    </div>
    <div class="mt-3">
      <p-multiSelect
        [options]="allAgencyTags"
        [(ngModel)]="selectedTagIds"
        optionLabel="name"
        optionValue="tagId"
        placeholder="Select tags"
        styleClass="w-full"
      />
      <p-button label="Save Tags" icon="pi pi-save" styleClass="mt-2" (onClick)="saveTags()" />
    </div>
  </p-panel>

</p-tabpanel>
```

- [ ] **Step 3: Commit**

```
git add frontend/eliteleads-ui/src/app/features/lead-center/components/lead-detail/
git commit -m "feat: lead-detail Overview restructured into 4 panels + Deal Info + Tags"
```

---

## Task 14: Angular lead-filters — add Rating, Country, Industry, Score filters

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/lead-filters.component.html`

- [ ] **Step 1: Extend `LeadFilters` interface in `lead-filter.service.ts`**

Replace the `LeadFilters` interface:

```typescript
export interface LeadFilters {
  searchText?: string;
  stages?: string[];
  owner?: string | number;
  startDate?: Date;
  endDate?: Date;
  source?: string | number;
  leadRating?: string[];
  country?: string;
  industry?: string;
  minScore?: number;
  maxScore?: number;
}
```

- [ ] **Step 2: Extend `lead-filters.component.ts`**

Add new state properties after the existing `endDate`:

```typescript
  // Dialog working copies
  dialogLeadRating: string[] = [];
  dialogCountry = '';
  dialogIndustry = '';
  dialogMinScore: number | null = null;
  dialogMaxScore: number | null = null;

  // Applied values
  selectedLeadRating: string[] = [];
  selectedCountry = '';
  selectedIndustry = '';
  selectedMinScore: number | null = null;
  selectedMaxScore: number | null = null;

  leadRatingOptions = ['Cold', 'Warm', 'Hot'];
```

Extend `openFiltersDialog()`:

```typescript
    this.dialogLeadRating = [...this.selectedLeadRating];
    this.dialogCountry = this.selectedCountry;
    this.dialogIndustry = this.selectedIndustry;
    this.dialogMinScore = this.selectedMinScore;
    this.dialogMaxScore = this.selectedMaxScore;
```

Extend `applyAndClose()`:

```typescript
    this.selectedLeadRating = [...this.dialogLeadRating];
    this.selectedCountry = this.dialogCountry;
    this.selectedIndustry = this.dialogIndustry;
    this.selectedMinScore = this.dialogMinScore;
    this.selectedMaxScore = this.dialogMaxScore;
```

Extend `clearFiltersInDialog()`:

```typescript
    this.dialogLeadRating = [];
    this.dialogCountry = '';
    this.dialogIndustry = '';
    this.dialogMinScore = null;
    this.dialogMaxScore = null;
```

Extend `clearFilter()` to handle new types — add cases to the switch:

```typescript
    case 'rating': this.selectedLeadRating = []; break;
    case 'country': this.selectedCountry = ''; break;
    case 'industry': this.selectedIndustry = ''; break;
    case 'score': this.selectedMinScore = null; this.selectedMaxScore = null; break;
```

Extend `clearFilters()`:

```typescript
    this.selectedLeadRating = [];
    this.selectedCountry = '';
    this.selectedIndustry = '';
    this.selectedMinScore = null;
    this.selectedMaxScore = null;
```

Extend `hasActiveFilters()`:

```typescript
    return this.selectedStages.length > 0
      || !!this.selectedOwner
      || !!this.selectedSource
      || !!this.startDate
      || !!this.endDate
      || this.selectedLeadRating.length > 0
      || !!this.selectedCountry
      || !!this.selectedIndustry
      || this.selectedMinScore != null
      || this.selectedMaxScore != null;
```

Extend `activeFilterCount` getter:

```typescript
    if (this.selectedLeadRating.length > 0) count++;
    if (this.selectedCountry) count++;
    if (this.selectedIndustry) count++;
    if (this.selectedMinScore != null || this.selectedMaxScore != null) count++;
```

Extend `emitFilters()`:

```typescript
      leadRating: this.selectedLeadRating.length > 0 ? this.selectedLeadRating : undefined,
      country: this.selectedCountry || undefined,
      industry: this.selectedIndustry || undefined,
      minScore: this.selectedMinScore ?? undefined,
      maxScore: this.selectedMaxScore ?? undefined,
```

- [ ] **Step 3: Extend `lead-filters.component.html` — add new filter section in dialog**

Add a new filter section between the Lead Attributes section and the Date Range section (after `</div>` closing the first `filter-section` and before `<div class="filter-divider"></div>`):

```html
    <div class="filter-divider"></div>

    <!-- Qualification Filters -->
    <div class="filter-section">
      <div class="filter-section-title">
        <i class="pi pi-star"></i>
        Qualification
      </div>

      <div class="field">
        <label><i class="pi pi-flag"></i> Lead Rating</label>
        <p-multiSelect
          [options]="leadRatingOptions"
          [(ngModel)]="dialogLeadRating"
          placeholder="Any rating"
          styleClass="w-full"
        />
      </div>

      <div class="two-col">
        <div class="field">
          <label><i class="pi pi-chart-bar"></i> Min Score</label>
          <input type="number" pInputText [(ngModel)]="dialogMinScore" placeholder="0" min="0" max="100" class="w-full" />
        </div>
        <div class="field">
          <label><i class="pi pi-chart-bar"></i> Max Score</label>
          <input type="number" pInputText [(ngModel)]="dialogMaxScore" placeholder="100" min="0" max="100" class="w-full" />
        </div>
      </div>

      <div class="two-col">
        <div class="field">
          <label><i class="pi pi-globe"></i> Country</label>
          <input type="text" pInputText [(ngModel)]="dialogCountry" placeholder="e.g. United States" class="w-full" />
        </div>
        <div class="field">
          <label><i class="pi pi-building"></i> Industry</label>
          <input type="text" pInputText [(ngModel)]="dialogIndustry" placeholder="e.g. Technology" class="w-full" />
        </div>
      </div>
    </div>
```

Also add filter pills for the new fields in the active pills row (after the `startDate || endDate` chip block):

```html
    @if (selectedLeadRating.length > 0) {
      <p-chip [label]="'Rating: ' + selectedLeadRating.join(', ')" [removable]="true" (onRemove)="clearFilter('rating')" />
    }
    @if (selectedCountry) {
      <p-chip [label]="'Country: ' + selectedCountry" [removable]="true" (onRemove)="clearFilter('country')" />
    }
    @if (selectedIndustry) {
      <p-chip [label]="'Industry: ' + selectedIndustry" [removable]="true" (onRemove)="clearFilter('industry')" />
    }
    @if (selectedMinScore != null || selectedMaxScore != null) {
      <p-chip [label]="'Score: ' + (selectedMinScore ?? 0) + '–' + (selectedMaxScore ?? 100)" [removable]="true" (onRemove)="clearFilter('score')" />
    }
```

- [ ] **Step 4: Commit**

```
git add frontend/eliteleads-ui/src/app/shared/services/lead-filter.service.ts frontend/eliteleads-ui/src/app/features/leads/components/lead-filters/
git commit -m "feat: add Rating, Country, Industry, Score filters to Advanced Filters dialog"
```

---

## Task 15: Angular lead-list — Rating/Score columns + enriched create dialog

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.ts`
- Modify: `frontend/eliteleads-ui/src/app/features/leads/components/lead-list/lead-list.component.html`

- [ ] **Step 1: Extend `applyFilters` in `lead-list.component.ts` to handle new filter fields**

In the `applyFilters` method, add after the `endDate` block:

```typescript
      if (filters.leadRating && filters.leadRating.length > 0) {
        if (!filters.leadRating.includes(lead.leadRating || '')) return false;
      }

      if (filters.country) {
        if (!lead.country?.toLowerCase().includes(filters.country.toLowerCase())) return false;
      }

      if (filters.industry) {
        if (!lead.industry?.toLowerCase().includes(filters.industry.toLowerCase())) return false;
      }

      if (filters.minScore != null && (lead.leadScore ?? -1) < filters.minScore) return false;
      if (filters.maxScore != null && (lead.leadScore ?? 101) > filters.maxScore) return false;
```

Update the `newLead` initial value to include new fields:

```typescript
  newLead: CreateLeadRequest = {
    firstName: '',
    lastName: '',
    isPublic: false,
    doNotCall: false,
    doNotEmail: false
  };
```

Add `leadRatingOptions` property:

```typescript
  leadRatingOptions = [
    { label: 'Cold', value: 'Cold' },
    { label: 'Warm', value: 'Warm' },
    { label: 'Hot', value: 'Hot' }
  ];
```

- [ ] **Step 2: Extend the table header and body in `lead-list.component.html`**

In `<ng-template #header>`, add two new `<th>` columns before Actions:

```html
              <th>Rating</th>
              <th>Score</th>
```

In `<ng-template #body let-lead>`, add matching `<td>` cells:

```html
              <td>
                @if (lead.leadRating) {
                  <p-tag [value]="lead.leadRating"
                    [severity]="lead.leadRating === 'Hot' ? 'danger' : lead.leadRating === 'Warm' ? 'warn' : 'info'" />
                } @else { — }
              </td>
              <td>{{ lead.leadScore ?? '—' }}</td>
```

Update `colspan` in `<ng-template #emptymessage>` from 8 to 10.

- [ ] **Step 3: Extend the Create Lead dialog in `lead-list.component.html`**

After the existing `Title` field and before `Source`, add:

```html
    <div class="form-row">
      <div class="field">
        <label>Mobile Phone</label>
        <input type="text" pInputText [(ngModel)]="newLead.mobilePhone" class="w-full" />
      </div>
      <div class="field">
        <label>Department</label>
        <input type="text" pInputText [(ngModel)]="newLead.department" class="w-full" />
      </div>
    </div>

    <div class="form-row">
      <div class="field">
        <label>Company Name</label>
        <input type="text" pInputText [(ngModel)]="newLead.companyName" placeholder="If no Company record" class="w-full" />
      </div>
      <div class="field">
        <label>Industry</label>
        <input type="text" pInputText [(ngModel)]="newLead.industry" class="w-full" />
      </div>
    </div>

    <div class="form-row">
      <div class="field">
        <label>City</label>
        <input type="text" pInputText [(ngModel)]="newLead.city" class="w-full" />
      </div>
      <div class="field">
        <label>Country</label>
        <input type="text" pInputText [(ngModel)]="newLead.country" class="w-full" />
      </div>
    </div>

    <div class="form-row">
      <div class="field">
        <label>LinkedIn URL</label>
        <input type="text" pInputText [(ngModel)]="newLead.linkedInUrl" class="w-full" />
      </div>
      <div class="field">
        <label>Lead Rating</label>
        <p-select [(ngModel)]="newLead.leadRating" [options]="leadRatingOptions" placeholder="Select rating" styleClass="w-full" />
      </div>
    </div>

    <div class="form-row">
      <div class="field" style="display:flex;align-items:center;gap:0.5rem;padding-top:1.5rem;">
        <p-checkbox [(ngModel)]="newLead.doNotCall" [binary]="true" inputId="doNotCall" />
        <label for="doNotCall">Do Not Call</label>
      </div>
      <div class="field" style="display:flex;align-items:center;gap:0.5rem;padding-top:1.5rem;">
        <p-checkbox [(ngModel)]="newLead.doNotEmail" [binary]="true" inputId="doNotEmail" />
        <label for="doNotEmail">Do Not Email</label>
      </div>
    </div>
```

Add `CheckboxModule` to the component imports array in `lead-list.component.ts`:

```typescript
import { CheckboxModule } from 'primeng/checkbox';
```

And add `CheckboxModule` to the `imports` array in `@Component`.

- [ ] **Step 4: Build Angular to verify no compile errors**

```
cd frontend/eliteleads-ui && ng build --configuration development 2>&1 | tail -20
```

Expected: `Application bundle generation complete.`

- [ ] **Step 5: Commit**

```
git add frontend/eliteleads-ui/src/app/features/leads/components/lead-list/
git commit -m "feat: lead-list Rating/Score columns + enriched create dialog with 8 new fields"
```

---

## Self-Review

### Spec coverage

| Spec section | Covered by task |
|---|---|
| 1.1 Contact channels (4 fields) | Task 1, 6, 7, 11 |
| 1.2 Location (6 fields) | Task 1, 6, 7, 11 |
| 1.3 Professional (3 fields) | Task 1, 6, 7, 11 |
| 1.4 Qualification (4 fields) | Task 1, 6, 7, 11 |
| 1.5 Contact prefs (2 fields) | Task 1, 6, 7, 11, 15 |
| 1.6 Attribution (5 fields) | Task 1, 6, 7, 11 |
| 2.1–2.3 LeadAcquisition (9 fields) | Task 2, 6, 8, 11, 13 |
| 3 Tags (LeadTags + junction) | Task 3, 4, 9, 10, 12 |
| 4.1 All DTOs updated | Task 6 |
| 4.2 LeadService filters/export/import | Task 7 |
| 4.2 MoveStageAsync WonAt/LostAt | Task 8 |
| 4.2 UpdateAcquiredLeadAsync | Task 8 |
| 4.2 LeadTagService CRUD | Task 9 |
| 5 Tag API endpoints | Task 10 |
| 6.1 Lead Detail 4-panel overview | Task 13 |
| 6.2 Advanced Filters new fields | Task 14 |
| 6.3 Rating/Score in table | Task 15 |
| 6.4 Enriched create dialog | Task 15 |
| 6.5 Angular models extended | Task 11 |
| 6.6 Deal Info section + Tags | Task 13 |
| 7 Single migration | Task 5 |

### Placeholder scan

No TBD, TODO, or "similar to Task N" patterns — all code blocks are complete.

### Type consistency

- `LeadTagDto` defined in Task 6, used in Tasks 8, 9, 10, 11 — consistent
- `AcquiredLeadResponseDto.tags` typed as `List<LeadTagDto>` (C#) / `LeadTagModel[]` (TS) — consistent
- `UpdateAcquiredLeadDto` defined in Task 6 (C#), Task 11 (TS), consumed in Task 8 service + Task 10 controller + Task 12 Angular service + Task 13 component — consistent
- `LeadAcquisition.Tags` navigation added in Task 4 (DbContext) and Task 2 (entity) — consistent
- Import template column positions in Task 7 (cells 1–25) match the `headers` array order — verified
