export const tenantPermissions = {
  view: "TENANT_VIEW",
  create: "TENANT_CREATE",
  update: "TENANT_UPDATE",
  delete: "TENANT_DELETE",
  restore: "TENANT_RESTORE",
  auditView: "TENANT_AUDIT_VIEW",
} as const;

export type TenantPermission = (typeof tenantPermissions)[keyof typeof tenantPermissions];

export function hasTenantPermission(permissions: readonly string[], permission: TenantPermission) {
  return permissions.includes(permission) || permissions.includes("ADMIN");
}
