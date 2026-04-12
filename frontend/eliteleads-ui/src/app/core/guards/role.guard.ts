// frontend/eliteleads-ui/src/app/core/guards/role.guard.ts

import { inject } from '@angular/core';
import { CanActivateFn, ActivatedRouteSnapshot, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const allowedRoles: string[] = route.data['roles'] ?? [];
  const userRoles = authService.getUserRoles();

  // SuperAdmin must never enter the regular app
  if (userRoles.includes('SuperAdmin')) {
    router.navigate(['/super-admin']);
    return false;
  }

  // Check if user has at least one of the allowed roles
  const hasRole = allowedRoles.some(r => userRoles.includes(r));
  if (!hasRole) {
    router.navigate(['/no-access']);
    return false;
  }

  return true;
};
