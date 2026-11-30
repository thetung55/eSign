"use client";

import { useEffect, useState } from "react";
import { Header } from "@/components/layout/header";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { extractErrorMessage } from "@/lib/error";
import { useAuthStore } from "@/stores/auth-store";
import { tenantService, type HostTenant } from "@/services/tenant.service";

export default function TenantsPage() {
  const isHostAdmin = useAuthStore((state) => state.user?.isSystemAdmin);
  const [tenants, setTenants] = useState<HostTenant[] | null>(null);
  const [error, setError] = useState("");
  const [isolated, setIsolated] = useState(false);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!isHostAdmin) return;
    let cancelled = false;
    tenantService.listTenants().then((result) => {
      if (!cancelled) setTenants(result);
    }).catch((failure: unknown) => {
      if (!cancelled) setError(extractErrorMessage(failure));
    });
    return () => { cancelled = true; };
  }, [isHostAdmin]);

  if (!isHostAdmin) return <p role="alert">Host administrator access is required.</p>;

  async function create(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    setSaving(true);
    setError("");
    try {
      const tenant = await tenantService.createTenant({
        name: String(values.get("name")).trim(),
        adminEmail: String(values.get("adminEmail")).trim(),
        connectionString: isolated ? String(values.get("connectionString")).trim() : undefined,
      });
      setTenants((current) => [...(current ?? []), tenant]);
      form.reset();
      setIsolated(false);
    } catch (failure) {
      setError(extractErrorMessage(failure));
    } finally {
      setSaving(false);
    }
  }

  return (
    <>
      <Header title="Tenants" />
      {error && <p role="alert" className="mb-4 text-danger">{error}</p>}
      <form className="mb-8 max-w-lg space-y-4 border border-rim p-5" onSubmit={create}>
        <Input label="Tenant name" name="name" required maxLength={200} />
        <Input label="Tenant administrator email" name="adminEmail" type="email" required />
        <label className="flex items-center gap-2 text-sm text-chalk">
          <input type="checkbox" checked={isolated} onChange={(event) => setIsolated(event.target.checked)} />
          Use an isolated database
        </label>
        {isolated && <Input label="Connection string for the prepared database"
          name="connectionString" type="password" autoComplete="off" required />}
        <Button type="submit" loading={saving}>Create tenant</Button>
      </form>
      <ul className="divide-y divide-rim border border-rim">
        {tenants?.map((tenant) => (
          <li key={tenant.id} className="flex justify-between gap-3 p-4">
            <span className="text-chalk">{tenant.name}</span>
            <span className="text-dim">{tenant.isIsolated ? "Isolated database" : "Shared database"}</span>
          </li>
        ))}
        {tenants?.length === 0 && <li className="p-4 text-dim">No tenants yet.</li>}
        {tenants === null && !error && <li className="p-4 text-dim">Loading tenants…</li>}
      </ul>
    </>
  );
}
