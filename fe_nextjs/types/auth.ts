export interface LoginRequest {
  userNameOrEmail: string;
  password: string;
  tenantId?: string;
}

export interface AuthTokens {
  accessToken: string;
  refreshToken: string;
}

export interface AuthUser {
  id: string;
  userName: string;
  email: string;
  permissions: string[];
  tenantId: string | null;
  isSystemAdmin: boolean;
  isTenantAdmin: boolean;
}

export interface TenantOption {
  id: string;
  name: string;
}

export interface OrganizationOption {
  id: string;
  name: string;
  parentId: string | null;
  level: number;
}

export interface OrganizationOptions {
  organizations: OrganizationOption[];
  defaultOrgId: string | null;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  user: AuthUser;
}
