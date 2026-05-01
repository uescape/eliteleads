import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SkeletonModule } from 'primeng/skeleton';
import { UserService } from '../../../../core/services/user.service';
import { AuthService } from '../../../../core/services/auth.service';
import { User } from '../../../../core/models/user.model';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, SkeletonModule],
  templateUrl: './admin-dashboard.component.html',
  styleUrl: './admin-dashboard.component.scss'
})
export class AdminDashboardComponent implements OnInit {
  users: User[] = [];
  loading = true;
  isSuperAdmin = false;

  constructor(private userService: UserService, private authService: AuthService) {}

  ngOnInit(): void {
    const user = this.authService.getCurrentUser();
    this.isSuperAdmin = user?.roles.includes('SuperAdmin') ?? false;
    this.userService.getAll().subscribe({
      next: (res) => { this.users = res.data || []; this.loading = false; },
      error: () => { this.loading = false; }
    });
  }

  get totalUsers(): number { return this.users.length; }
  get activeUsers(): number { return this.users.filter(u => u.isActive).length; }
  get inactiveUsers(): number { return this.users.filter(u => !u.isActive).length; }

  get roleCounts(): { role: string; count: number }[] {
    const map = new Map<string, number>();
    this.users.forEach(u => u.roles.forEach(r => map.set(r, (map.get(r) ?? 0) + 1)));
    return Array.from(map.entries()).map(([role, count]) => ({ role, count }))
      .sort((a, b) => b.count - a.count);
  }

  get recentUsers(): User[] {
    return [...this.users]
      .sort((a, b) => new Date(b.createdAt ?? 0).getTime() - new Date(a.createdAt ?? 0).getTime())
      .slice(0, 5);
  }
}
