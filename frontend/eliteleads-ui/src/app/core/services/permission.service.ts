// frontend/eliteleads-ui/src/app/core/services/permission.service.ts

import { Injectable } from '@angular/core';
import { Permission } from '../models/permissions';

@Injectable({ providedIn: 'root' })
export class PermissionService {
  private permissions = new Set<string>();

  load(permissions: string[]): void {
    this.permissions = new Set(permissions);
  }

  has(permission: Permission): boolean {
    return this.permissions.has(permission);
  }

  hasAny(permissions: Permission[]): boolean {
    return permissions.some(p => this.permissions.has(p));
  }

  clear(): void {
    this.permissions = new Set();
  }
}
