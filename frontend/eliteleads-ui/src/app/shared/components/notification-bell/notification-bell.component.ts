import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { NotificationService } from '../../../core/services/notification.service';
import { NotificationPanelComponent } from '../notification-panel/notification-panel.component';

@Component({
  selector: 'app-notification-bell',
  standalone: true,
  imports: [CommonModule, NotificationPanelComponent],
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
