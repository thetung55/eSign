import type { Metadata } from "next";
import { TenantManagement } from "@/components/tenants/tenant-management";

export const metadata: Metadata = {
  title: "Tenant Management | ProjectCore",
  description: "Manage tenant hierarchy, lifecycle, and audit history.",
};

export default function TenantsPage() {
  return (
    <div className="animate-fade-in">
      <TenantManagement />
    </div>
  );
}
