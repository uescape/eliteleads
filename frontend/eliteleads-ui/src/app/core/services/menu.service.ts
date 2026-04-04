import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import { MenuItemDto, RoleDto, RoleMenuAssignmentDto } from '../models/menu.model';

@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly apiUrl = `${environment.apiUrl}/menus`;

  constructor(private http: HttpClient) {}

  getMyMenus(): Observable<MenuItemDto[]> {
    return this.http.get<ApiResponse<MenuItemDto[]>>(`${this.apiUrl}/my-menus`).pipe(
      map(r => r.data ?? [])
    );
  }

  getAllMenus(): Observable<MenuItemDto[]> {
    return this.http.get<ApiResponse<MenuItemDto[]>>(this.apiUrl).pipe(
      map(r => r.data ?? [])
    );
  }

  getAllRoles(): Observable<RoleDto[]> {
    return this.http.get<ApiResponse<RoleDto[]>>(`${this.apiUrl}/roles`).pipe(
      map(r => r.data ?? [])
    );
  }

  getRoleMenus(roleId: number): Observable<RoleMenuAssignmentDto> {
    return this.http.get<ApiResponse<RoleMenuAssignmentDto>>(`${this.apiUrl}/roles/${roleId}`).pipe(
      map(r => r.data!)
    );
  }

  updateRoleMenus(roleId: number, menuIds: number[]): Observable<void> {
    return this.http.put<void>(`${this.apiUrl}/roles/${roleId}`, { menuIds });
  }
}
