import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';
import { ButtonModule } from 'primeng/button';

@Component({
  selector: 'app-no-access',
  standalone: true,
  imports: [ButtonModule],
  template: `
    <div class="no-access-wrapper">
      <div class="no-access-card">
        <i class="pi pi-shield no-access-icon"></i>
        <h2 class="no-access-title">Restricted Area</h2>
        <p class="no-access-message">
          You don't have permission to view this page.<br>
          Your current role: <strong>{{ role }}</strong>
        </p>
        <div class="no-access-actions">
          <p-button label="Go to Dashboard" icon="pi pi-home" (click)="goHome()" />
          <p-button label="Sign Out" icon="pi pi-sign-out" severity="secondary" (click)="logout()" />
        </div>
      </div>
    </div>
  `,
  styles: [`
    .no-access-wrapper {
      display: flex;
      align-items: center;
      justify-content: center;
      height: 100vh;
      background: var(--surface-ground);
    }
    .no-access-card {
      text-align: center;
      padding: 3rem 4rem;
      background: var(--surface-card);
      border-radius: 12px;
      box-shadow: var(--card-shadow);
      max-width: 420px;
    }
    .no-access-icon {
      font-size: 3rem;
      color: var(--primary-color);
      margin-bottom: 1rem;
    }
    .no-access-title {
      font-size: 1.75rem;
      font-weight: 700;
      margin: 0 0 0.75rem;
      color: var(--text-color);
    }
    .no-access-message {
      color: var(--text-color-secondary);
      margin: 0 0 1.75rem;
      line-height: 1.6;
    }
    .no-access-actions {
      display: flex;
      gap: 0.75rem;
      justify-content: center;
      flex-wrap: wrap;
    }
  `]
})
export class NoAccessComponent {
  role: string;

  constructor(private authService: AuthService, private router: Router) {
    this.role = this.authService.getUserRoles()[0] ?? 'Unknown';
  }

  goHome(): void {
    this.router.navigate(['/insights/dashboard']);
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/auth/login']);
  }
}
