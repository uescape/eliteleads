# Notification Engine — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a full-stack notification system that creates in-app notifications when key actions occur (task assigned, lead assigned, stage changed, campaign updated), and surfaces them in the Angular app via a bell icon with unread count + notification drawer.

**Architecture:** New `Notification` entity in Domain; `NotificationService` in Application injected into existing services (LeadWorkflowService, CampaignService) that call `CreateAsync` at action points. `NotificationsController` exposes 4 REST endpoints. Frontend uses a 60s polling interval for unread count. A Hangfire daily cleanup job deletes notifications older than 90 days.

**Tech Stack:** ASP.NET Core, EF Core, Hangfire (already installed), Angular 19, PrimeNG `Drawer` + `Badge` + `OverlayPanel`

---

## File Map

### Backend

| File | Action |
|---|---|
| `EliteLeads.Domain/Entities/Notification.cs` | Create |
| `EliteLeads.Infrastructure/Data/AppDbContext.cs` | Modify — add `DbSet<Notification>` |
| `EliteLeads.Application/DTOs/NotificationDto.cs` | Create |
| `EliteLeads.Application/Interfaces/INotificationService.cs` | Create |
| `EliteLeads.Application/Services/NotificationService.cs` | Create |
| `EliteLeads.API/Controllers/NotificationsController.cs` | Create |
| `EliteLeads.Application/Services/LeadWorkflowService.cs` | Modify — inject + call INotificationService |
| `EliteLeads.Application/Services/CampaignService.cs` | Modify — inject + call INotificationService |
| `EliteLeads.Infrastructure/Jobs/NotificationCleanupJob.cs` | Create |
| `EliteLeads.API/Program.cs` | Modify — register NotificationService, schedule cleanup job |
| `EliteLeads.Infrastructure/Data/Migrations/` | Create migration via CLI |

### Frontend

| File | Action |
|---|---|
| `frontend/.../core/models/notification.model.ts` | Create |
| `frontend/.../core/services/notification.service.ts` | Create |
| `frontend/.../shared/components/notification-bell/notification-bell.component.{ts,html,scss}` | Create |
| `frontend/.../shared/components/notification-panel/notification-panel.component.{ts,html,scss}` | Create |
| `frontend/.../layout/layout.component.html` | Modify — add bell to topbar-right |
| `frontend/.../layout/layout.component.ts` | Modify — import NotificationBellComponent |

Base paths: `EliteLeads.*/` and `frontend/eliteleads-ui/src/app/`

---

## Task 1: Notification Entity & Migration

**Files:**
- Create: `EliteLeads.Domain/Entities/Notification.cs`
- Modify: `EliteLeads.Infrastructure/Data/AppDbContext.cs`

- [ ] **Step 1: Create the entity**

```csharp
// EliteLeads.Domain/Entities/Notification.cs
namespace EliteLeads.Domain.Entities;

public class Notification
{
    public long NotificationId { get; set; }
    public long UserId { get; set; }
    public long AgencyId { get; set; }

    // Type constants: "TaskAssigned" | "LeadAssigned" | "StageChanged" | "CampaignUpdated" | "TaskDue" | "NoteAdded"
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? EntityType { get; set; }  // "Lead" | "Campaign" | "Task"
    public long? EntityId { get; set; }

    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationUser User { get; set; } = null!;
}
```

- [ ] **Step 2: Add DbSet to AppDbContext**

In `EliteLeads.Infrastructure/Data/AppDbContext.cs`, add alongside the other DbSets:
```csharp
public DbSet<Notification> Notifications { get; set; }
```

In `OnModelCreating`, add the index for efficient unread count queries:
```csharp
modelBuilder.Entity<Notification>(e =>
{
    e.HasKey(n => n.NotificationId);
    e.HasIndex(n => new { n.UserId, n.IsRead });
    e.HasIndex(n => n.CreatedAt);
    e.HasOne(n => n.User)
     .WithMany()
     .HasForeignKey(n => n.UserId)
     .OnDelete(DeleteBehavior.Cascade);
});
```

- [ ] **Step 3: Create and apply migration**

```powershell
cd D:\Projects\EliteLeads
dotnet ef migrations add AddNotifications --project EliteLeads.Infrastructure --startup-project EliteLeads.API
dotnet ef database update --project EliteLeads.Infrastructure --startup-project EliteLeads.API
```

Expected output: `Done.`

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.Domain/Entities/Notification.cs EliteLeads.Infrastructure/Data/AppDbContext.cs EliteLeads.Infrastructure/Data/Migrations/
git commit -m "feat: add Notification entity and EF migration"
```

---

## Task 2: NotificationService (Application Layer)

**Files:**
- Create: `EliteLeads.Application/DTOs/NotificationDto.cs`
- Create: `EliteLeads.Application/Interfaces/INotificationService.cs`
- Create: `EliteLeads.Application/Services/NotificationService.cs`

- [ ] **Step 1: Create DTOs**

```csharp
// EliteLeads.Application/DTOs/NotificationDto.cs
namespace EliteLeads.Application.DTOs;

public class NotificationResponseDto
{
    public long NotificationId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public long? EntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UnreadCountDto
{
    public int Count { get; set; }
}
```

- [ ] **Step 2: Create interface**

```csharp
// EliteLeads.Application/Interfaces/INotificationService.cs
namespace EliteLeads.Application.Interfaces;

public interface INotificationService
{
    Task CreateAsync(long userId, long agencyId, string type, string title, string message,
                     string? entityType = null, long? entityId = null);
    Task<ApiResponse<int>> GetUnreadCountAsync(long userId);
    Task<ApiResponse<PagedResultDto<NotificationResponseDto>>> GetNotificationsAsync(long userId, int page, int pageSize);
    Task<ApiResponse<bool>> MarkAsReadAsync(long notificationId, long userId);
    Task<ApiResponse<bool>> MarkAllAsReadAsync(long userId);
    Task DeleteOlderThanAsync(DateTime cutoff);
}
```

- [ ] **Step 3: Implement NotificationService**

```csharp
// EliteLeads.Application/Services/NotificationService.cs
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EliteLeads.Application.Services;

public class NotificationService(AppDbContext context) : INotificationService
{
    public async Task CreateAsync(long userId, long agencyId, string type, string title, string message,
                                  string? entityType = null, long? entityId = null)
    {
        var notification = new Notification
        {
            UserId     = userId,
            AgencyId   = agencyId,
            Type       = type,
            Title      = title,
            Message    = message,
            EntityType = entityType,
            EntityId   = entityId,
            IsRead     = false,
            CreatedAt  = DateTime.UtcNow
        };
        context.Notifications.Add(notification);
        await context.SaveChangesAsync();
    }

    public async Task<ApiResponse<int>> GetUnreadCountAsync(long userId)
    {
        var count = await context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .CountAsync();
        return ApiResponse<int>.Ok(count);
    }

    public async Task<ApiResponse<PagedResultDto<NotificationResponseDto>>> GetNotificationsAsync(
        long userId, int page, int pageSize)
    {
        var query = context.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationResponseDto
            {
                NotificationId = n.NotificationId,
                Type           = n.Type,
                Title          = n.Title,
                Message        = n.Message,
                EntityType     = n.EntityType,
                EntityId       = n.EntityId,
                IsRead         = n.IsRead,
                CreatedAt      = n.CreatedAt
            })
            .ToListAsync();

        return ApiResponse<PagedResultDto<NotificationResponseDto>>.Ok(new PagedResultDto<NotificationResponseDto>
        {
            Items      = items,
            TotalCount = total,
            Page       = page,
            PageSize   = pageSize
        });
    }

    public async Task<ApiResponse<bool>> MarkAsReadAsync(long notificationId, long userId)
    {
        var n = await context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);
        if (n == null) return ApiResponse<bool>.Fail("Notification not found");
        n.IsRead = true;
        await context.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    public async Task<ApiResponse<bool>> MarkAllAsReadAsync(long userId)
    {
        await context.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return ApiResponse<bool>.Ok(true, "All notifications marked as read");
    }

    public async Task DeleteOlderThanAsync(DateTime cutoff)
    {
        await context.Notifications
            .Where(n => n.CreatedAt < cutoff)
            .ExecuteDeleteAsync();
    }
}
```

- [ ] **Step 4: Verify build**

```powershell
dotnet build EliteLeads.API
```
Expected: Build succeeded, 0 errors.

- [ ] **Step 5: Commit**

```bash
git add EliteLeads.Application/DTOs/NotificationDto.cs EliteLeads.Application/Interfaces/INotificationService.cs EliteLeads.Application/Services/NotificationService.cs
git commit -m "feat: add NotificationService with CRUD and unread count"
```

---

## Task 3: NotificationsController

**Files:**
- Create: `EliteLeads.API/Controllers/NotificationsController.cs`

- [ ] **Step 1: Create the controller**

```csharp
// EliteLeads.API/Controllers/NotificationsController.cs
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = GetCurrentUserId();
        var result = await notificationService.GetNotificationsAsync(userId, page, pageSize);
        return Ok(result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = GetCurrentUserId();
        var result = await notificationService.GetUnreadCountAsync(userId);
        return Ok(result);
    }

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(long id)
    {
        var userId = GetCurrentUserId();
        var result = await notificationService.MarkAsReadAsync(id, userId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = GetCurrentUserId();
        var result = await notificationService.MarkAllAsReadAsync(userId);
        return Ok(result);
    }

    private long GetCurrentUserId() =>
        long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
```

- [ ] **Step 2: Register NotificationService in Program.cs**

In `EliteLeads.API/Program.cs`, alongside other service registrations:
```csharp
builder.Services.AddScoped<INotificationService, NotificationService>();
```

- [ ] **Step 3: Build and test via Swagger**

```powershell
dotnet run --project EliteLeads.API
```

Open `https://localhost:{port}/swagger`, authenticate, and call:
- `GET /api/notifications/unread-count` → `{ success: true, data: 0 }`
- `GET /api/notifications` → `{ success: true, data: { items: [], totalCount: 0 } }`

- [ ] **Step 4: Commit**

```bash
git add EliteLeads.API/Controllers/NotificationsController.cs EliteLeads.API/Program.cs
git commit -m "feat: add NotificationsController with get, unread-count, mark-read endpoints"
```

---

## Task 4: Wire Notification Triggers into Existing Services

**Files:**
- Modify: `EliteLeads.Application/Services/LeadWorkflowService.cs`
- Modify: `EliteLeads.Application/Services/CampaignService.cs`

- [ ] **Step 1: Inject INotificationService into LeadWorkflowService**

In `LeadWorkflowService.cs` constructor, add `INotificationService notificationService` parameter and store it as a field.

- [ ] **Step 2: Notify on task assignment**

In `CreateTaskAsync`, after `SaveChangesAsync()`, add:
```csharp
if (dto.AssignedToUserId.HasValue && dto.AssignedToUserId != createdById)
{
    var leadName = $"{acquisition.FirstName} {acquisition.LastName}".Trim();
    await _notificationService.CreateAsync(
        userId:     dto.AssignedToUserId.Value,
        agencyId:   acquisition.AgencyId,
        type:       "TaskAssigned",
        title:      "New task assigned to you",
        message:    $"\"{task.Title}\" for lead {leadName}",
        entityType: "Task",
        entityId:   task.TaskId
    );
}
```

- [ ] **Step 3: Notify on pipeline stage change**

In `UpdateAcquiredLeadStageAsync` (or equivalent method that changes `PipelineStageId`), after saving, add:
```csharp
// Notify the lead owner if stage changed
var stageName = stage.StageName;
var previousOwnerId = acquisition.OwnerId;
if (previousOwnerId.HasValue && previousOwnerId != requestingUserId)
{
    await _notificationService.CreateAsync(
        userId:     previousOwnerId.Value,
        agencyId:   acquisition.AgencyId,
        type:       "StageChanged",
        title:      "Lead moved to new stage",
        message:    $"{acquisition.FirstName} {acquisition.LastName} moved to \"{stageName}\"",
        entityType: "Lead",
        entityId:   acquisition.AcquisitionId
    );
}
```

- [ ] **Step 4: Notify on lead assignment (if AssignOwner exists)**

In `LeadsController.AssignOwner` or `LeadService.AssignOwnerAsync`, after saving the new owner, add:
```csharp
await _notificationService.CreateAsync(
    userId:     newOwnerId,
    agencyId:   agencyId,
    type:       "LeadAssigned",
    title:      "A lead has been assigned to you",
    message:    $"{lead.FirstName} {lead.LastName} is now in your queue",
    entityType: "Lead",
    entityId:   lead.LeadId
);
```

- [ ] **Step 5: Inject INotificationService into CampaignService**

In `CampaignService.cs` constructor, add `INotificationService notificationService` parameter.

In `AddLeadToCampaignAsync`, after saving, notify the campaign creator:
```csharp
if (campaign.CreatedBy != requestingUserId)
{
    await _notificationService.CreateAsync(
        userId:     campaign.CreatedBy,
        agencyId:   campaign.AgencyId,
        type:       "CampaignUpdated",
        title:      "Lead added to your campaign",
        message:    $"A lead was added to \"{campaign.Name}\"",
        entityType: "Campaign",
        entityId:   campaign.CampaignId
    );
}
```

- [ ] **Step 6: Build and verify**

```powershell
dotnet build EliteLeads.API
```
Expected: Build succeeded, 0 errors.

- [ ] **Step 7: Commit**

```bash
git add EliteLeads.Application/Services/LeadWorkflowService.cs EliteLeads.Application/Services/CampaignService.cs
git commit -m "feat: wire notification triggers — task assigned, stage changed, lead assigned, campaign updated"
```

---

## Task 5: Hangfire Cleanup Job

**Files:**
- Create: `EliteLeads.Infrastructure/Jobs/NotificationCleanupJob.cs`
- Modify: `EliteLeads.API/Program.cs`

- [ ] **Step 1: Create the job class**

```csharp
// EliteLeads.Infrastructure/Jobs/NotificationCleanupJob.cs
using EliteLeads.Application.Interfaces;

namespace EliteLeads.Infrastructure.Jobs;

public class NotificationCleanupJob(INotificationService notificationService)
{
    public async Task RunAsync()
    {
        var cutoff = DateTime.UtcNow.AddDays(-90);
        await notificationService.DeleteOlderThanAsync(cutoff);
    }
}
```

- [ ] **Step 2: Schedule the recurring job in Program.cs**

After the Hangfire setup block, add:
```csharp
RecurringJob.AddOrUpdate<NotificationCleanupJob>(
    "notification-cleanup",
    job => job.RunAsync(),
    Cron.Daily
);
```

Also register the job class as transient:
```csharp
builder.Services.AddTransient<NotificationCleanupJob>();
```

- [ ] **Step 3: Commit**

```bash
git add EliteLeads.Infrastructure/Jobs/NotificationCleanupJob.cs EliteLeads.API/Program.cs
git commit -m "feat: add daily Hangfire cleanup job for notifications older than 90 days"
```

---

## Task 6: Angular Notification Models & Service

**Files:**
- Create: `frontend/.../core/models/notification.model.ts`
- Create: `frontend/.../core/services/notification.service.ts`

- [ ] **Step 1: Create models**

```typescript
// core/models/notification.model.ts
export interface NotificationDto {
  notificationId: number;
  type: 'TaskAssigned' | 'LeadAssigned' | 'StageChanged' | 'CampaignUpdated' | 'NoteAdded' | string;
  title: string;
  message: string;
  entityType?: 'Lead' | 'Campaign' | 'Task' | string;
  entityId?: number;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationPage {
  items: NotificationDto[];
  totalCount: number;
  page: number;
  pageSize: number;
}
```

- [ ] **Step 2: Create Angular service**

```typescript
// core/services/notification.service.ts
import { Injectable, OnDestroy } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, interval, Subscription, switchMap, startWith } from 'rxjs';
import { environment } from '../../../environments/environment';
import { NotificationDto, NotificationPage } from '../models/notification.model';

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
  private apiUrl = `${environment.apiUrl}/notifications`;
  private unreadCount$ = new BehaviorSubject<number>(0);
  private pollSub?: Subscription;

  readonly unreadCount = this.unreadCount$.asObservable();

  constructor(private http: HttpClient) {}

  startPolling(): void {
    if (this.pollSub) return;
    this.pollSub = interval(60_000).pipe(
      startWith(0),
      switchMap(() => this.http.get<any>(`${this.apiUrl}/unread-count`))
    ).subscribe({
      next: (res) => this.unreadCount$.next(res.data ?? 0),
      error: () => {}
    });
  }

  stopPolling(): void {
    this.pollSub?.unsubscribe();
    this.pollSub = undefined;
  }

  getNotifications(page = 1, pageSize = 20) {
    return this.http.get<any>(`${this.apiUrl}?page=${page}&pageSize=${pageSize}`);
  }

  markAsRead(id: number) {
    return this.http.put<any>(`${this.apiUrl}/${id}/read`, {});
  }

  markAllAsRead() {
    return this.http.put<any>(`${this.apiUrl}/read-all`, {});
  }

  refreshCount(): void {
    this.http.get<any>(`${this.apiUrl}/unread-count`).subscribe({
      next: (res) => this.unreadCount$.next(res.data ?? 0)
    });
  }

  ngOnDestroy(): void { this.stopPolling(); }
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/core/models/notification.model.ts frontend/eliteleads-ui/src/app/core/services/notification.service.ts
git commit -m "feat: add Angular NotificationService with 60s polling"
```

---

## Task 7: NotificationBellComponent + NotificationPanelComponent

**Files:**
- Create: `shared/components/notification-bell/notification-bell.component.{ts,html,scss}`
- Create: `shared/components/notification-panel/notification-panel.component.{ts,html,scss}`

- [ ] **Step 1: Create NotificationPanelComponent**

```typescript
// shared/components/notification-panel/notification-panel.component.ts
import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { BadgeModule } from 'primeng/badge';
import { SkeletonModule } from 'primeng/skeleton';
import { NotificationService } from '../../../core/services/notification.service';
import { NotificationDto } from '../../../core/models/notification.model';

@Component({
  selector: 'app-notification-panel',
  standalone: true,
  imports: [CommonModule, RouterModule, DrawerModule, ButtonModule, BadgeModule, SkeletonModule],
  templateUrl: './notification-panel.component.html',
  styleUrls: ['./notification-panel.component.scss']
})
export class NotificationPanelComponent implements OnChanges {
  @Input() visible = false;
  @Output() visibleChange = new EventEmitter<boolean>();

  notifications: NotificationDto[] = [];
  loading = false;
  hasMore = false;
  private page = 1;

  constructor(private notifService: NotificationService) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['visible'] && this.visible) {
      this.page = 1;
      this.loadNotifications();
    }
  }

  loadNotifications(): void {
    this.loading = true;
    this.notifService.getNotifications(this.page, 20).subscribe({
      next: (res) => {
        const data = res.data;
        this.notifications = this.page === 1 ? (data?.items ?? []) : [...this.notifications, ...(data?.items ?? [])];
        this.hasMore = (data?.items?.length ?? 0) === 20;
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  loadMore(): void {
    this.page++;
    this.loadNotifications();
  }

  markRead(n: NotificationDto): void {
    if (n.isRead) return;
    this.notifService.markAsRead(n.notificationId).subscribe(() => {
      n.isRead = true;
      this.notifService.refreshCount();
    });
  }

  markAllRead(): void {
    this.notifService.markAllAsRead().subscribe(() => {
      this.notifications.forEach(n => n.isRead = true);
      this.notifService.refreshCount();
    });
  }

  close(): void {
    this.visible = false;
    this.visibleChange.emit(false);
  }

  getIcon(type: string): string {
    const icons: Record<string, string> = {
      TaskAssigned:    'pi-check-circle',
      LeadAssigned:    'pi-user-plus',
      StageChanged:    'pi-arrow-right-arrow-left',
      CampaignUpdated: 'pi-megaphone',
      NoteAdded:       'pi-comment',
    };
    return 'pi ' + (icons[type] ?? 'pi-bell');
  }

  timeAgo(dateStr: string): string {
    const diff = Date.now() - new Date(dateStr).getTime();
    const mins = Math.floor(diff / 60000);
    if (mins < 1) return 'just now';
    if (mins < 60) return `${mins}m ago`;
    const hrs = Math.floor(mins / 60);
    if (hrs < 24) return `${hrs}h ago`;
    return `${Math.floor(hrs / 24)}d ago`;
  }
}
```

```html
<!-- shared/components/notification-panel/notification-panel.component.html -->
<p-drawer
  [(visible)]="visible"
  (onHide)="close()"
  position="right"
  [style]="{ width: '380px' }"
  [modal]="true"
>
  <ng-template #header>
    <div class="np-header">
      <span class="font-semibold text-lg">Notifications</span>
      @if (notifications.some(n => !n.isRead)) {
        <p-button label="Mark all read" severity="secondary" [text]="true" size="small" (onClick)="markAllRead()" />
      }
    </div>
  </ng-template>

  @if (loading && notifications.length === 0) {
    <div class="np-list">
      @for (i of [1,2,3,4]; track i) {
        <div class="np-skeleton">
          <p-skeleton shape="circle" size="36px" />
          <div style="flex:1">
            <p-skeleton height="0.9rem" width="70%" />
            <p-skeleton height="0.75rem" width="90%" styleClass="mt-1" />
          </div>
        </div>
      }
    </div>
  } @else if (notifications.length === 0) {
    <div class="np-empty">
      <i class="pi pi-bell np-empty-icon"></i>
      <p>No notifications yet</p>
    </div>
  } @else {
    <div class="np-list">
      @for (n of notifications; track n.notificationId) {
        <div class="np-item" [class.unread]="!n.isRead" (click)="markRead(n)">
          <div class="np-icon-wrap">
            <i [class]="getIcon(n.type)"></i>
          </div>
          <div class="np-content">
            <div class="np-title">{{ n.title }}</div>
            <div class="np-message">{{ n.message }}</div>
            <div class="np-time">{{ timeAgo(n.createdAt) }}</div>
          </div>
          @if (!n.isRead) { <div class="np-dot"></div> }
        </div>
      }
      @if (hasMore) {
        <div class="np-load-more">
          <p-button label="Load more" severity="secondary" [text]="true" size="small" [loading]="loading" (onClick)="loadMore()" />
        </div>
      }
    </div>
  }
</p-drawer>
```

```scss
/* shared/components/notification-panel/notification-panel.component.scss */
.np-header { display: flex; align-items: center; justify-content: space-between; width: 100%; }
.np-list { display: flex; flex-direction: column; }
.np-skeleton { display: flex; gap: 0.75rem; padding: 1rem; align-items: center; }
.np-empty { display: flex; flex-direction: column; align-items: center; justify-content: center; height: 200px; color: var(--p-text-muted-color); gap: 0.5rem; }
.np-empty-icon { font-size: 2.5rem; }
.np-item {
  display: flex; align-items: flex-start; gap: 0.75rem; padding: 0.875rem 1rem;
  cursor: pointer; border-bottom: 1px solid var(--p-surface-200);
  position: relative; transition: background 0.15s;
  &:hover { background: var(--p-surface-100); }
  &.unread { background: color-mix(in srgb, var(--p-primary-color) 5%, transparent); }
}
.np-icon-wrap {
  width: 36px; height: 36px; border-radius: 50%; flex-shrink: 0;
  background: var(--p-surface-200); display: flex; align-items: center; justify-content: center;
  i { color: var(--p-primary-color); font-size: 0.9rem; }
}
.np-content { flex: 1; min-width: 0; }
.np-title { font-weight: 600; font-size: 0.875rem; margin-bottom: 2px; }
.np-message { font-size: 0.82rem; color: var(--p-text-muted-color); line-height: 1.4; }
.np-time { font-size: 0.75rem; color: var(--p-text-muted-color); margin-top: 4px; }
.np-dot { width: 8px; height: 8px; border-radius: 50%; background: var(--p-primary-color); flex-shrink: 0; margin-top: 6px; }
.np-load-more { padding: 0.75rem; display: flex; justify-content: center; }
```

- [ ] **Step 2: Create NotificationBellComponent**

```typescript
// shared/components/notification-bell/notification-bell.component.ts
import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { BadgeModule } from 'primeng/badge';
import { ButtonModule } from 'primeng/button';
import { NotificationService } from '../../../core/services/notification.service';
import { NotificationPanelComponent } from '../notification-panel/notification-panel.component';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [CommonModule, BadgeModule, ButtonModule, NotificationPanelComponent],
  templateUrl: './notification-bell.component.html',
  styleUrls: ['./notification-bell.component.scss']
})
export class NotificationBellComponent implements OnInit, OnDestroy {
  unreadCount = 0;
  panelVisible = false;
  private sub?: Subscription;

  constructor(private notifService: NotificationService) {}

  ngOnInit(): void {
    this.notifService.startPolling();
    this.sub = this.notifService.unreadCount.subscribe(c => this.unreadCount = c);
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  openPanel(): void { this.panelVisible = true; }
}
```

```html
<!-- shared/components/notification-bell/notification-bell.component.html -->
<div class="bell-wrap">
  <button class="bell-btn" (click)="openPanel()" [title]="unreadCount + ' unread notifications'">
    <i class="pi pi-bell"></i>
    @if (unreadCount > 0) {
      <span class="bell-badge">{{ unreadCount > 99 ? '99+' : unreadCount }}</span>
    }
  </button>
</div>

<app-notification-panel [(visible)]="panelVisible" />
```

```scss
/* shared/components/notification-bell/notification-bell.component.scss */
.bell-wrap { position: relative; display: inline-flex; }
.bell-btn {
  width: 38px; height: 38px; border: none; background: none; cursor: pointer;
  border-radius: 50%; display: flex; align-items: center; justify-content: center;
  color: var(--p-text-color); transition: background 0.15s;
  &:hover { background: var(--p-surface-200); }
  i { font-size: 1.2rem; }
}
.bell-badge {
  position: absolute; top: 2px; right: 2px;
  background: var(--p-red-500); color: white;
  font-size: 0.65rem; font-weight: 700; min-width: 16px; height: 16px;
  border-radius: 8px; display: flex; align-items: center; justify-content: center;
  padding: 0 3px; line-height: 1;
}
```

- [ ] **Step 3: Commit**

```bash
git add frontend/eliteleads-ui/src/app/shared/components/notification-bell/ frontend/eliteleads-ui/src/app/shared/components/notification-panel/
git commit -m "feat: add NotificationBellComponent and NotificationPanelComponent"
```

---

## Task 8: Wire Bell into App Layout

**Files:**
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.html`
- Modify: `frontend/eliteleads-ui/src/app/layout/layout.component.ts`

- [ ] **Step 1: Import NotificationBellComponent in layout.component.ts**

Add import:
```typescript
import { NotificationBellComponent } from '../shared/components/notification-bell/notification-bell.component';
```

Add to `imports` array in `@Component`:
```typescript
NotificationBellComponent
```

- [ ] **Step 2: Add bell to topbar-right in layout.component.html**

Find the `<div class="topbar-right">` block. Add the bell component just before the profile avatar:
```html
<div class="topbar-right">
  <app-notification-bell />
  <!-- existing profile avatar code stays here -->
  <span class="profile-avatar">{{ getUserInitials() }}</span>
  ...
</div>
```

- [ ] **Step 3: Verify TypeScript compiles**

```powershell
cd frontend/eliteleads-ui && npx tsc --noEmit 2>&1 | head -30
```

- [ ] **Step 4: Commit**

```bash
git add frontend/eliteleads-ui/src/app/layout/layout.component.html frontend/eliteleads-ui/src/app/layout/layout.component.ts
git commit -m "feat: add notification bell to app topbar"
```

---

## Task 9: End-to-End Verification

- [ ] **Step 1: Start both servers**

```powershell
# Terminal 1
dotnet run --project EliteLeads.API

# Terminal 2
cd frontend/eliteleads-ui && ng serve
```

- [ ] **Step 2: Trigger a notification via Swagger**

- Log in via Swagger and get a JWT token
- Create a task assigned to a different user via `POST /api/workflow/acquired-leads/{id}/tasks`
- Verify a `Notification` row appears in the DB for the assignee

- [ ] **Step 3: Verify UI**

1. Log in as the assigned-to user in the browser
2. Bell icon appears in topbar
3. Bell shows unread badge count (> 0)
4. Click bell → notification panel slides in from right
5. Notification shows correct title, message, and time-ago
6. Click notification → dot disappears, count decrements
7. Click "Mark all read" → all dots disappear, badge clears
8. Wait 60s → count refreshes automatically (can test by inserting a row in DB directly)

- [ ] **Step 4: Final commit**

```bash
git add -A
git commit -m "feat: notification engine complete — backend triggers, REST endpoints, Angular bell + panel"
```
