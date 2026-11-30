"use client";

import { useEffect, useState } from "react";
import { Header } from "@/components/layout/header";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { extractErrorMessage } from "@/lib/error";
import { tenantService, type MemberAccess, type TenantRole } from "@/services/tenant.service";
import { useAuthStore } from "@/stores/auth-store";

type Administration = Awaited<ReturnType<typeof tenantService.listAdministration>>;
const fieldClass = "block w-full border border-rim bg-surface p-2 text-chalk";
const sectionClass = "space-y-4 border border-rim p-5";
const emptyAccess: MemberAccess = { roleIds: [], orgIds: [], defaultOrgId: null };

function selectedValues(select: HTMLSelectElement) {
  return Array.from(select.selectedOptions, (option) => option.value);
}

export default function TenantAdministrationPage() {
  const isTenantAdmin = useAuthStore((state) => state.user?.isTenantAdmin);
  const [data, setData] = useState<Administration | null>(null);
  const [editRole, setEditRole] = useState<TenantRole | null>(null);
  const [memberId, setMemberId] = useState("");
  const [access, setAccess] = useState<MemberAccess>(emptyAccess);
  const [error, setError] = useState("");
  const [status, setStatus] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (!isTenantAdmin) return;
    let cancelled = false;
    tenantService.listAdministration().then((result) => {
      if (!cancelled) setData(result);
    }).catch((failure: unknown) => {
      if (!cancelled) setError(extractErrorMessage(failure));
    });
    return () => { cancelled = true; };
  }, [isTenantAdmin]);

  async function run(operation: () => Promise<void>, message = "") {
    setBusy(true);
    setError("");
    setStatus("");
    try {
      await operation();
      setStatus(message);
    } catch (failure) {
      setError(extractErrorMessage(failure));
    } finally {
      setBusy(false);
    }
  }

  if (!isTenantAdmin) return <p role="alert">Tenant administrator access is required.</p>;

  const refresh = async () => setData(await tenantService.listAdministration());

  return (
    <>
      <Header title="Tenant Administration" />
      {error && <p role="alert" className="mb-4 text-danger">{error}</p>}
      {status && <p role="status" className="mb-4 text-ok">{status}</p>}
      {!data && !error && <p>Loading tenant administration…</p>}
      {data && (
        <div className="grid gap-5 xl:grid-cols-2">
          <section className={sectionClass}>
            <h2 className="text-xl text-chalk">Organizations</h2>
            <ul className="text-sm text-dim">
              {data.organizations.map((org) => (
                <li key={org.id} style={{ paddingInlineStart: org.level * 16 }}>{org.name}</li>
              ))}
            </ul>
            <form className="space-y-3" onSubmit={(event) => {
              event.preventDefault();
              const form = event.currentTarget;
              const values = new FormData(form);
              void run(async () => {
                await tenantService.createOrganization({
                  name: String(values.get("name")),
                  parentId: String(values.get("parentId")) || null,
                });
                form.reset();
                await refresh();
              }, "Organization created");
            }}>
              <Input label="Organization name" name="name" required maxLength={200} />
              {data.organizations.length > 0 ? (
                <label className="block text-sm text-chalk">
                  Parent organization
                  <select name="parentId" className={fieldClass} required>
                    <option value="">Select a parent</option>
                    {data.organizations.map((org) => <option key={org.id} value={org.id}>{org.name}</option>)}
                  </select>
                </label>
              ) : <input type="hidden" name="parentId" value="" />}
              <Button type="submit" disabled={busy}>Create organization</Button>
            </form>
          </section>

          <section className={sectionClass}>
            <h2 className="text-xl text-chalk">Roles</h2>
            <ul className="space-y-2">
              {data.roles.map((role) => (
                <li key={role.id} className="flex items-center justify-between gap-3">
                  <span>{role.name}</span>
                  <div className="flex gap-2">
                    <Button size="sm" variant="secondary" disabled={busy} onClick={() => setEditRole(role)}>Edit</Button>
                    <Button size="sm" variant="danger" disabled={busy} onClick={() => {
                      if (window.confirm(`Delete the role ${role.name}?`))
                        void run(async () => { await tenantService.deleteRole(role.id); setEditRole(null); await refresh(); }, "Role deleted");
                    }}>Delete</Button>
                  </div>
                </li>
              ))}
            </ul>
            <form key={editRole?.id ?? "new-role"} className="space-y-3" onSubmit={(event) => {
              event.preventDefault();
              const form = event.currentTarget;
              const values = new FormData(form);
              void run(async () => {
                await tenantService.saveRole({
                  id: editRole?.id,
                  name: String(values.get("name")),
                  description: String(values.get("description")),
                  permissionIds: values.getAll("permissions").map(String),
                });
                form.reset();
                setEditRole(null);
                await refresh();
              }, "Role saved");
            }}>
              <Input label="Role name" name="name" defaultValue={editRole?.name} required maxLength={100} />
              <Input label="Description" name="description" defaultValue={editRole?.description ?? ""} maxLength={500} />
              <label className="block text-sm text-chalk">
                Permissions
                <select className={fieldClass} name="permissions" multiple defaultValue={editRole?.permissionIds ?? []}>
                  {data.permissions.map((permission) => (
                    <option key={permission.id} value={permission.id}>{permission.code}</option>
                  ))}
                </select>
              </label>
              <Button type="submit" disabled={busy}>{editRole ? "Save role" : "Create role"}</Button>
              {editRole && <Button type="button" variant="ghost" onClick={() => setEditRole(null)}>Cancel editing</Button>}
            </form>
          </section>

          <section className={sectionClass}>
            <h2 className="text-xl text-chalk">Members</h2>
            <form className="space-y-3" onSubmit={(event) => {
              event.preventDefault();
              const form = event.currentTarget;
              const email = String(new FormData(form).get("email"));
              void run(async () => {
                await tenantService.addMember(email);
                form.reset();
                await refresh();
              }, "Member added");
            }}>
              <Input label="Existing account email" name="email" type="email" required />
              <Button type="submit" disabled={busy}>Add member</Button>
            </form>
            <label className="block text-sm text-chalk">
              Manage member access
              <select value={memberId} className={fieldClass} disabled={busy} onChange={(event) => {
                const id = event.target.value;
                if (!id) {
                  setMemberId("");
                  setAccess(emptyAccess);
                  return;
                }
                void run(async () => {
                  setAccess(await tenantService.getMemberAccess(id));
                  setMemberId(id);
                });
              }}>
                <option value="">Select a member</option>
                {data.members.map((member) => (
                  <option key={member.id} value={member.id}>
                    {member.email}{member.isTenantAdmin ? " (Tenant Admin)" : ""}
                  </option>
                ))}
              </select>
            </label>
            {memberId && (
              <div className="space-y-4">
                <label className="block text-sm text-chalk">
                  Member roles
                  <select multiple className={fieldClass} value={access.roleIds} onChange={(event) => {
                    const roleIds = selectedValues(event.target);
                    setAccess((current) => ({ ...current, roleIds }));
                  }}>
                    {data.roles.map((role) => <option key={role.id} value={role.id}>{role.name}</option>)}
                  </select>
                </label>
                <Button type="button" disabled={busy} onClick={() => {
                  void run(() => tenantService.saveMemberRoles(memberId, access.roleIds), "Member roles saved");
                }}>Save member roles</Button>
                <label className="block text-sm text-chalk">
                  Assigned organizations
                  <select multiple className={fieldClass} value={access.orgIds} onChange={(event) => {
                    const orgIds = selectedValues(event.target);
                    setAccess((current) => ({
                      ...current, orgIds,
                      defaultOrgId: current.defaultOrgId && orgIds.includes(current.defaultOrgId) ? current.defaultOrgId : null,
                    }));
                  }}>
                    {data.organizations.map((org) => <option key={org.id} value={org.id}>{org.name}</option>)}
                  </select>
                </label>
                <label className="block text-sm text-chalk">
                  Default organization
                  <select className={fieldClass} value={access.defaultOrgId ?? ""} onChange={(event) => {
                    const defaultOrgId = event.target.value || null;
                    setAccess((current) => ({ ...current, defaultOrgId }));
                  }}>
                    <option value="">Tenant workspace</option>
                    {data.organizations.filter((org) => access.orgIds.includes(org.id)).map((org) =>
                      <option key={org.id} value={org.id}>{org.name}</option>)}
                  </select>
                </label>
                <Button type="button" disabled={busy} onClick={() => {
                  void run(() => tenantService.saveMemberOrganizations(memberId, access.orgIds, access.defaultOrgId),
                    "Member organizations saved");
                }}>Save member organizations</Button>
              </div>
            )}
          </section>
        </div>
      )}
    </>
  );
}
