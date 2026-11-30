import api from "@/lib/api";
import type { ApiResponse } from "@/types/api";
import type { OrganizationOptions } from "@/types/auth";

export interface HostTenant {
  id: string;
  name: string;
  isIsolated: boolean;
}

export interface TenantRole {
  id: string;
  name: string;
  description: string | null;
  permissionIds: string[];
}

export interface TenantPermission {
  id: string;
  code: string;
  description: string | null;
}

export interface TenantMember {
  id: string;
  userName: string;
  email: string;
  isTenantAdmin: boolean;
}

export interface MemberAccess {
  roleIds: string[];
  orgIds: string[];
  defaultOrgId: string | null;
}

export interface WorkspaceInfo {
  id: string;
  name: string;
  canEdit: boolean;
}

const host = "/api/host/tenants";
const tenant = "/api/tenant";
const adminRequest = { skipOrgScope: true };

export const tenantService = {
  async listTenants() {
    return (await api.get<ApiResponse<HostTenant[]>>(host)).data.data;
  },
  async createTenant(input: { name: string; adminEmail: string; connectionString?: string }) {
    return (await api.post<ApiResponse<HostTenant>>(host, input)).data.data;
  },
  async listAdministration() {
    const [roles, permissions, members, organizations] = await Promise.all([
      api.get<ApiResponse<TenantRole[]>>(`${tenant}/roles`, adminRequest),
      api.get<ApiResponse<TenantPermission[]>>(`${tenant}/roles/permissions`, adminRequest),
      api.get<ApiResponse<TenantMember[]>>(`${tenant}/members`, adminRequest),
      api.get<ApiResponse<OrganizationOptions>>(`${tenant}/organizations`, adminRequest),
    ]);
    return {
      roles: roles.data.data,
      permissions: permissions.data.data,
      members: members.data.data,
      organizations: organizations.data.data.organizations,
    };
  },
  async createOrganization(input: { name: string; parentId: string | null }) {
    await api.post(`${tenant}/organizations`, input, adminRequest);
  },
  async saveRole(input: { id?: string; name: string; description: string; permissionIds: string[] }) {
    const { id, name, description, permissionIds } = input;
    if (id) {
      await api.put(`${tenant}/roles/${id}`, { name, description, permissionIds }, adminRequest);
    } else {
      await api.post(`${tenant}/roles`, { roleName: name, description, permissionIds }, adminRequest);
    }
  },
  async deleteRole(id: string) {
    await api.delete(`${tenant}/roles/${id}`, adminRequest);
  },
  async addMember(email: string) {
    await api.post(`${tenant}/members`, { email }, adminRequest);
  },
  async getMemberAccess(userId: string) {
    return (await api.get<ApiResponse<MemberAccess>>(`${tenant}/members/${userId}/access`, adminRequest)).data.data;
  },
  async saveMemberRoles(userId: string, roleIds: string[]) {
    await api.put(`${tenant}/members/${userId}/roles`, { roleIds }, adminRequest);
  },
  async saveMemberOrganizations(userId: string, orgIds: string[], defaultOrgId: string | null) {
    await api.put(`${tenant}/organizations/members/${userId}`, { orgIds, defaultOrgId }, adminRequest);
  },
  async workspace(orgId: string | null) {
    return (await api.get<ApiResponse<WorkspaceInfo>>(
      orgId ? `${tenant}/workspace/organization` : `${tenant}/workspace`,
    )).data.data;
  },
  async renameOrganization(name: string) {
    return (await api.patch<ApiResponse<WorkspaceInfo>>(`${tenant}/workspace/organization`, { name })).data.data;
  },
};
