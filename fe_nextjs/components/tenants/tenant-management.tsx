"use client";

import { FormEvent, useEffect, useMemo, useState } from "react";
import toast from "react-hot-toast";
import {
  tenantApi,
  type TenantAuditLog,
  type TenantInput,
  type TenantNode,
} from "@/lib/tenant-api";
import {
  hasTenantPermission,
  tenantPermissions,
  type TenantPermission,
} from "@/lib/tenant-permissions";

type FlatTenant = TenantNode & { depth: number };
type TenantFormState = TenantInput & { id?: string };

const allTenantPermissions = Object.values(tenantPermissions);

function flatten(nodes: TenantNode[], depth = 0): FlatTenant[] {
  return nodes.flatMap((node) => [
    { ...node, depth },
    ...flatten(node.children ?? [], depth + 1),
  ]);
}

function descendantsOf(tenant: TenantNode): Set<string> {
  return new Set(flatten(tenant.children ?? []).map((child) => child.id));
}

function formatAuditPayload(value: string | null) {
  if (!value) return "—";
  try {
    return JSON.stringify(JSON.parse(value), null, 2);
  } catch {
    return value;
  }
}

function PermissionGate({ permissions, permission, children }: { permissions: string[]; permission: TenantPermission; children: React.ReactNode }) {
  return hasTenantPermission(permissions, permission) ? children : null;
}

export function TenantManagement({ permissions = allTenantPermissions }: { permissions?: string[] }) {
  const [tree, setTree] = useState<TenantNode[]>([]);
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState<"all" | "active" | "deleted">("all");
  const [view, setView] = useState<"tree" | "list">("tree");
  const [form, setForm] = useState<TenantFormState | null>(null);
  const [auditTarget, setAuditTarget] = useState<TenantNode | null>(null);
  const [auditLogs, setAuditLogs] = useState<TenantAuditLog[] | null>(null);
  const [auditError, setAuditError] = useState<string | null>(null);

  const loadTree = async () => {
    setLoading(true);
    try {
      setTree(await tenantApi.getTree());
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Unable to load tenants");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { void loadTree(); }, []);

  const flat = useMemo(() => flatten(tree), [tree]);
  const visible = useMemo(() => flat.filter((tenant) => {
    const matchesQuery = `${tenant.code} ${tenant.name}`.toLowerCase().includes(query.trim().toLowerCase());
    const matchesStatus = status === "all" || (status === "deleted" ? tenant.isDeleted : !tenant.isDeleted);
    return matchesQuery && matchesStatus;
  }), [flat, query, status]);

  const activeCount = flat.filter((tenant) => !tenant.isDeleted).length;
  const deletedCount = flat.length - activeCount;
  const editingNode = form?.id ? flat.find((tenant) => tenant.id === form.id) : undefined;
  const excludedParents = editingNode ? descendantsOf(editingNode) : new Set<string>();

  const openAudit = async (tenant: TenantNode) => {
    setAuditTarget(tenant);
    setAuditLogs(null);
    setAuditError(null);
    try {
      setAuditLogs(await tenantApi.getAuditLogs(tenant.id));
    } catch (error) {
      setAuditError(error instanceof Error ? error.message : "Audit history is unavailable.");
    }
  };

  const submitForm = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!form) return;
    if (!form.code.trim() || !form.name.trim()) {
      toast.error("Code and name are required.");
      return;
    }

    setSubmitting(true);
    try {
      const payload = { code: form.code.trim(), name: form.name.trim(), parentId: form.parentId || null };
      if (form.id) {
        await tenantApi.update(form.id, payload);
        toast.success("Tenant updated.");
      } else {
        await tenantApi.create(payload);
        toast.success("Tenant created.");
      }
      setForm(null);
      await loadTree();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Unable to save tenant.");
    } finally {
      setSubmitting(false);
    }
  };

  const softDelete = async (tenant: TenantNode) => {
    if (!confirm(`Soft delete ${tenant.code}? This action does not permanently remove data.`)) return;
    try {
      await tenantApi.softDelete(tenant.id);
      toast.success("Tenant soft deleted.");
      await loadTree();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Unable to delete tenant.");
    }
  };

  const restore = async (tenant: TenantNode) => {
    try {
      await tenantApi.restore(tenant.id);
      toast.success("Tenant restored.");
      await loadTree();
    } catch (error) {
      toast.error(error instanceof Error ? error.message : "Unable to restore tenant.");
    }
  };

  if (!hasTenantPermission(permissions, tenantPermissions.view)) {
    return <section className="rounded-3xl border border-rim bg-surface p-10 text-center"><h1 className="font-display text-4xl text-gold-hi">Tenant management</h1><p className="mt-3 text-mist">You do not have permission to view tenant data.</p></section>;
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-col gap-5 rounded-3xl border border-rim bg-surface p-7 lg:flex-row lg:items-end lg:justify-between">
        <div><p className="text-xs font-semibold uppercase tracking-[0.3em] text-gold">Organization scope</p><h1 className="mt-2 font-display text-5xl text-gold-hi">Tenant management</h1><p className="mt-3 max-w-2xl text-sm text-mist">Manage hierarchy, lifecycle, and audit history without exposing a hard-delete path.</p></div>
        <PermissionGate permissions={permissions} permission={tenantPermissions.create}><button onClick={() => setForm({ code: "", name: "", parentId: null })} className="rounded-xl bg-gold px-5 py-3 text-sm font-bold text-void hover:bg-gold-hi">Create tenant</button></PermissionGate>
      </header>

      <div className="grid gap-4 sm:grid-cols-3">
        {[{ label: "Total tenants", value: flat.length }, { label: "Active", value: activeCount }, { label: "Soft deleted", value: deletedCount }].map((item) => <div key={item.label} className="rounded-2xl border border-rim bg-surface-hi p-5"><p className="text-xs uppercase tracking-wider text-mist">{item.label}</p><p className="mt-2 font-mono text-3xl text-chalk">{item.value}</p></div>)}
      </div>

      <div className="rounded-3xl border border-rim bg-surface p-5">
        <div className="mb-5 flex flex-col gap-3 lg:flex-row lg:items-center lg:justify-between"><div className="flex flex-1 flex-col gap-3 sm:flex-row"><input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Search code or name" className="min-w-0 rounded-xl border border-rim bg-void px-4 py-3 text-sm outline-none focus:border-gold" /><select value={status} onChange={(event) => setStatus(event.target.value as typeof status)} className="rounded-xl border border-rim bg-void px-4 py-3 text-sm outline-none focus:border-gold"><option value="all">All statuses</option><option value="active">Active</option><option value="deleted">Soft deleted</option></select></div><div className="flex gap-2"><button onClick={() => setView("tree")} className={`rounded-lg px-3 py-2 text-sm ${view === "tree" ? "bg-gold-ghost text-gold-hi" : "text-mist"}`}>Tree</button><button onClick={() => setView("list")} className={`rounded-lg px-3 py-2 text-sm ${view === "list" ? "bg-gold-ghost text-gold-hi" : "text-mist"}`}>List</button><button onClick={() => void loadTree()} className="rounded-lg border border-rim px-3 py-2 text-sm text-mist hover:text-chalk">Refresh</button></div></div>

        {loading ? <div className="rounded-2xl border border-rim bg-void p-8 text-mist">Loading tenant hierarchy…</div> : visible.length === 0 ? <div className="rounded-2xl border border-dashed border-rim bg-void p-8 text-center text-mist">No tenants match the current filters.</div> : <div className="overflow-x-auto rounded-2xl border border-rim"><table className="min-w-full divide-y divide-rim text-left text-sm"><thead className="bg-void text-xs uppercase tracking-wider text-mist"><tr><th className="px-4 py-3">Tenant</th><th className="px-4 py-3">Hierarchy</th><th className="px-4 py-3">Status</th><th className="px-4 py-3 text-right">Actions</th></tr></thead><tbody className="divide-y divide-rim">{visible.map((tenant) => <tr key={tenant.id} className={tenant.isDeleted ? "bg-danger-dim/20" : "bg-surface/30"}><td className="px-4 py-4"><div style={{ paddingLeft: view === "tree" ? `${tenant.depth * 22}px` : undefined }} className="flex items-center gap-2"><span className="font-mono text-gold">{view === "tree" && tenant.depth > 0 ? "└" : ""}</span><div><p className="font-semibold text-chalk">{tenant.code}</p><p className="text-xs text-mist">{tenant.name}</p></div></div></td><td className="px-4 py-4 font-mono text-xs text-mist">L{tenant.left} · R{tenant.right} · level {tenant.level}</td><td className="px-4 py-4"><span className={`rounded-full px-3 py-1 text-xs ${tenant.isDeleted ? "bg-danger-dim text-danger" : "bg-ok-dim text-ok"}`}>{tenant.isDeleted ? "Deleted" : "Active"}</span></td><td className="px-4 py-4"><div className="flex justify-end gap-2"><PermissionGate permissions={permissions} permission={tenantPermissions.auditView}><button onClick={() => void openAudit(tenant)} className="rounded-lg border border-rim px-3 py-2 text-xs text-mist hover:text-chalk">Audit</button></PermissionGate>{!tenant.isDeleted && <PermissionGate permissions={permissions} permission={tenantPermissions.update}><button onClick={() => setForm({ id: tenant.id, code: tenant.code, name: tenant.name, parentId: tenant.parentId })} className="rounded-lg border border-rim px-3 py-2 text-xs text-gold-hi">Edit</button></PermissionGate>}{tenant.isDeleted ? <PermissionGate permissions={permissions} permission={tenantPermissions.restore}><button onClick={() => void restore(tenant)} className="rounded-lg border border-ok px-3 py-2 text-xs text-ok">Restore</button></PermissionGate> : <PermissionGate permissions={permissions} permission={tenantPermissions.delete}><button onClick={() => void softDelete(tenant)} className="rounded-lg border border-danger px-3 py-2 text-xs text-danger">Delete</button></PermissionGate>}</div></td></tr>)}</tbody></table></div>}
      </div>

      {form && <div className="fixed inset-0 z-40 grid place-items-center bg-black/70 p-4"><form onSubmit={submitForm} className="w-full max-w-lg rounded-3xl border border-rim bg-surface p-6 shadow-2xl"><div className="mb-5 flex items-center justify-between"><h2 className="font-display text-3xl text-gold-hi">{form.id ? "Edit tenant" : "Create tenant"}</h2><button type="button" onClick={() => setForm(null)} className="text-mist hover:text-chalk">Close</button></div><div className="space-y-4"><label className="block text-sm text-mist">Code<input value={form.code} onChange={(event) => setForm({ ...form, code: event.target.value })} className="mt-1 w-full rounded-xl border border-rim bg-void px-4 py-3 text-chalk outline-none focus:border-gold" /></label><label className="block text-sm text-mist">Name<input value={form.name} onChange={(event) => setForm({ ...form, name: event.target.value })} className="mt-1 w-full rounded-xl border border-rim bg-void px-4 py-3 text-chalk outline-none focus:border-gold" /></label><label className="block text-sm text-mist">Parent tenant<select value={form.parentId ?? ""} onChange={(event) => setForm({ ...form, parentId: event.target.value || null })} className="mt-1 w-full rounded-xl border border-rim bg-void px-4 py-3 text-chalk outline-none focus:border-gold"><option value="">No parent</option>{flat.filter((tenant) => tenant.id !== form.id && !excludedParents.has(tenant.id) && !tenant.isDeleted).map((tenant) => <option key={tenant.id} value={tenant.id}>{"— ".repeat(tenant.depth)}{tenant.code} · {tenant.name}</option>)}</select></label></div><div className="mt-6 flex justify-end gap-3"><button type="button" onClick={() => setForm(null)} className="rounded-xl border border-rim px-4 py-3 text-sm text-mist">Cancel</button><button disabled={submitting} className="rounded-xl bg-gold px-4 py-3 text-sm font-bold text-void disabled:opacity-60">{submitting ? "Saving…" : "Save tenant"}</button></div></form></div>}

      {auditTarget && <div className="fixed inset-y-0 right-0 z-40 w-full max-w-xl overflow-y-auto border-l border-rim bg-surface p-6 shadow-2xl"><div className="mb-6 flex items-start justify-between"><div><p className="text-xs uppercase tracking-wider text-gold">Audit history</p><h2 className="font-display text-3xl text-gold-hi">{auditTarget.code}</h2></div><button onClick={() => setAuditTarget(null)} className="text-mist hover:text-chalk">Close</button></div>{auditError ? <p className="rounded-xl border border-danger bg-danger-dim p-4 text-sm text-danger">{auditError}</p> : auditLogs === null ? <p className="text-mist">Loading audit history…</p> : auditLogs.length === 0 ? <p className="text-mist">No audit events found.</p> : <div className="space-y-4">{auditLogs.map((log) => <article key={log.id} className="rounded-2xl border border-rim bg-void p-4"><div className="flex items-center justify-between"><span className="font-mono text-xs text-gold-hi">{log.action}</span><time className="text-xs text-mist">{new Date(log.performedAt).toLocaleString()}</time></div><p className="mt-2 text-xs text-mist">Actor: {log.performedBy ?? "System"}</p><div className="mt-3 grid gap-3"><pre className="overflow-x-auto rounded-lg bg-surface p-3 text-[11px] text-mist">Before: {formatAuditPayload(log.beforeData)}</pre><pre className="overflow-x-auto rounded-lg bg-surface p-3 text-[11px] text-mist">After: {formatAuditPayload(log.afterData)}</pre></div></article>)}</div>}</div>}
    </section>
  );
}
