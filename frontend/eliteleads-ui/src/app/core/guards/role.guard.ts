import { inject } from '@angular/core';
import { CanActivateFn, ActivatedRouteSnapshot, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  const allowedRoles: string[] = route.data['roles'] ?? [];
  const userRoles = authService.getUserRoles();

  // SuperAdmin has access to every route in the authenticated shell
  if (userRoles.includes('SuperAdmin')) {
    return true;
  }

  const hasRole = allowedRoles.some(r => userRoles.includes(r));
  if (!hasRole) {
    router.navigate(['/no-access']);
    return false;
  }

  return true;
};
