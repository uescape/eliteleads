import { Component, Input, Output, EventEmitter, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { DrawerModule } from 'primeng/drawer';
import { ButtonModule } from 'primeng/button';
import { SkeletonModule } from 'primeng/skeleton';
import { NotificationService } from '../../../core/services/notification.service';
import { NotificationDto } from '../../../core/models/notification.model';

@Component({
  selector: 'app-notification-panel',
  standalone: true,
  imports: [CommonModule, DrawerModule, ButtonModule, SkeletonModule],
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

  constructor(
    private notifService: NotificationService,
    private router: Router
  ) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['visible'] && this.visible) {
      this.page = 1;
      this.loadNotifications(true);
    }
  }

  loadNotifications(reset = false): void {
    this.loading = true;
    this.notifService.getNotifications(this.page, 20).subscribe({
      next: (res) => {
        const items = res.data?.items ?? [];
        const total = res.data?.totalCount ?? 0;
        this.notifications = reset ? items : [...this.notifications, ...items];
        this.hasMore = (this.page * 20) < total;
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  loadMore(): void {
    this.page++;
    this.loadNotifications(false);
  }

  markRead(n: NotificationDto): void {
    const navigate = () => {
      const route = this.getEntityRoute(n);
      if (route) {
        this.close();
        this.router.navigate(route);
      }
    };

    if (n.isRead) {
      navigate();
      return;
    }
    this.notifService.markAsRead(n.notificationId).subscribe(() => {
      n.isRead = true;
      this.notifService.refreshCount();
      navigate();
    });
  }

  getEntityRoute(n: NotificationDto): any[] | null {
    if (!n.entityId) return null;
    switch (n.entityType) {
      case 'Lead':     return ['/leads/leads', n.entityId];
      case 'Campaign': return ['/leads/campaigns', n.entityId];
      case 'Task':     return ['/leads/tasks'];
      default:         return null;
    }
  }

  get hasUnread(): boolean {
    return this.notifications.some(n => !n.isRead);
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
