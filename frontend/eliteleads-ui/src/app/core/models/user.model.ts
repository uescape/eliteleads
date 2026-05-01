export interface User {
  id: number;
  email: string;
  fullName: string;
  userName?: string;
  isActive: boolean;
  lastLogin?: string;
  createdAt?: string;
  roles: string[];
  agencyId?: number;
  agencyName?: string;
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: string;
  agencyId?: number;
}

export interface UpdateUserRequest {
  fullName?: string;
  email?: string;
  isActive?: boolean;
}
