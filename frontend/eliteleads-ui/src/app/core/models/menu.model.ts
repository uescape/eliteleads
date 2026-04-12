export interface MenuItemDto {
  menuId: number;
  menuName: string;
  menuPath: string | null;
  parentMenuId: number | null;
  displayOrder: number;
  icon: string | null;
  children: MenuItemDto[];
}

export interface RoleDto {
  roleId: number;
  roleName: string;
}

export interface RoleMenuAssignmentDto {
  roleId: number;
  roleName: string;
  assignedMenuIds: number[];
}

export interface UserMenuAssignmentDto {
  menuId: number;
  menuName: string;
  menuPath: string | null;
  parentMenuId: number | null;
  displayOrder: number;
  roleGranted: boolean;
  userOverride: boolean | null;  // null = no override
  effectiveAccess: boolean;
}

export interface UpdateUserMenuOverridesRequest {
  overrides: Record<number, boolean | null>;  // menuId → true|false|null
}
