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
