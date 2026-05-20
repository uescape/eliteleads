import { Component, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PopoverModule } from 'primeng/popover';
import { Popover } from 'primeng/popover';
import { SkeletonModule } from 'primeng/skeleton';
import { UserService } from '../../../core/services/user.service';

interface MemberSummary {
  id: number;
  fullName: string;
  email: string;
  roleName?: string;
}

@Component({
  selector: 'app-member-quick-view',
  standalone: true,
  imports: [CommonModule, PopoverModule, SkeletonModule],
  templateUrl: './member-quick-view.component.html',
  styleUrls: ['./member-quick-view.component.scss']
})
export class MemberQuickViewComponent {
  @ViewChild('op') overlayPanel!: Popover;

  member: MemberSummary | null = null;
  loading = false;

  constructor(private userService: UserService) {}

  show(event: Event, userId: number): void {
    this.member = null;
    this.loading = true;
    this.overlayPanel.show(event);
    this.userService.getById(userId).subscribe({
      next: (res) => {
        const u = res.data;
        if (u) {
          this.member = {
            id: u.id,
            fullName: u.fullName || u.email,
            email: u.email,
            roleName: u.roles?.[0]
          };
        }
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  getInitials(name?: string): string {
    if (!name) return '?';
    return name.split(' ').map(p => p[0]).join('').toUpperCase().slice(0, 2);
  }
}
