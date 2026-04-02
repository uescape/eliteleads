export interface User {
  id: number;
  email: string;
  fullName: string;
  userName?: string;
  isActive: boolean;
  lastLogin?: string;
  createdAt?: string;
  roles: string[];
}

export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: string;
}

export interface UpdateUserRequest {
  fullName?: string;
  email?: string;
  isActive?: boolean;
}
