import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Search, UserCheck, UserX, Users } from "lucide-react";
import { roleApi, userApi } from "../../api/endpoints";
import type { CreateUserRequest } from "../../api/types";
import { useAuth } from "../../auth/AuthContext";
import { Permissions } from "../../auth/permissions";
import { Banner, EmptyState, Field, Modal, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { fmtDateTime } from "../../lib/format";

export function UsersPage() {
  const { user: me, can } = useAuth();
  const qc = useQueryClient();
  const [search, setSearch] = useState("");
  const [debounced, setDebounced] = useState("");
  const [roleId, setRoleId] = useState<number | "">("");
  const [status, setStatus] = useState<"" | "active" | "inactive">("");
  const [creating, setCreating] = useState(false);
  const [notice, setNotice] = useState<{ kind: "error" | "success"; text: string } | null>(null);

  useEffect(() => {
    const t = setTimeout(() => setDebounced(search.trim()), 300);
    return () => clearTimeout(t);
  }, [search]);

  const filter = { search: debounced || undefined, roleId: roleId || undefined, isActive: status === "" ? undefined : status === "active" };
  const users = useQuery({ queryKey: ["users", filter], queryFn: () => userApi.all(filter) });
  const roles = useQuery({ queryKey: ["roles"], queryFn: roleApi.all });
  const canRoles = can(Permissions.RolesManage);

  const refresh = () => { qc.invalidateQueries({ queryKey: ["users"] }); qc.invalidateQueries({ queryKey: ["roles"] }); };
  const fail = (e: Error) => setNotice({ kind: "error", text: e.message });
  const setActive = useMutation({
    mutationFn: ({ id, active }: { id: number; active: boolean }) => userApi.setStatus(id, active),
    onSuccess: (u) => { setNotice({ kind: "success", text: `${u.fullName} is now ${u.isActive ? "active" : "deactivated"}.` }); refresh(); },
    onError: fail,
  });
  const setRole = useMutation({
    mutationFn: ({ id, role }: { id: number; role: number }) => userApi.setRole(id, role),
    onSuccess: (u) => { setNotice({ kind: "success", text: `${u.fullName} is now ${u.roleName}.` }); refresh(); },
    onError: fail,
  });

  return (
    <>
      <PageHeader
        title="Users"
        subtitle="Every account in the system. Create accounts, change roles and deactivate users."
        actions={<button className="btn-primary" onClick={() => setCreating(true)}><Plus className="h-4 w-4" /> New user</button>}
      />

      <div className="card mb-5 flex flex-wrap items-end gap-3 p-4">
        <label className="relative min-w-64 flex-1">
          <span className="label">Search</span>
          <Search className="pointer-events-none absolute bottom-2.5 left-3 h-4 w-4 text-slate-400" />
          <input className="input pl-9" placeholder="Name or email" value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <label>
          <span className="label">Role</span>
          <select className="input" value={roleId} onChange={(e) => setRoleId(e.target.value ? Number(e.target.value) : "")}>
            <option value="">All roles</option>
            {(roles.data ?? []).map((r) => <option key={r.roleId} value={r.roleId}>{r.roleName}</option>)}
          </select>
        </label>
        <label>
          <span className="label">Status</span>
          <select className="input" value={status} onChange={(e) => setStatus(e.target.value as typeof status)}>
            <option value="">All</option>
            <option value="active">Active</option>
            <option value="inactive">Deactivated</option>
          </select>
        </label>
      </div>

      {notice && <div className="mb-4"><Banner kind={notice.kind}>{notice.text}</Banner></div>}

      {users.isLoading ? <PageLoader /> : (users.data ?? []).length === 0 ? (
        <div className="card"><EmptyState icon={<Users className="h-6 w-6" />} title="No users match" /></div>
      ) : (
        <div className="card overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
              <tr><th className="px-4 py-2.5">User</th><th className="px-4 py-2.5">Role</th><th className="px-4 py-2.5 text-right">Houses</th><th className="px-4 py-2.5">Last sign-in</th><th className="px-4 py-2.5">Status</th><th className="px-4 py-2.5" /></tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {users.data!.map((u) => {
                const self = u.userId === me?.userId;
                const busy = (setActive.isPending && setActive.variables?.id === u.userId) || (setRole.isPending && setRole.variables?.id === u.userId);
                return (
                  <tr key={u.userId} className={u.isActive ? "" : "bg-slate-50/60 text-slate-500"}>
                    <td className="px-4 py-2.5">
                      <p className="font-medium text-slate-900">{u.fullName}{self && <span className="ml-2 text-xs font-normal text-brand-700">you</span>}</p>
                      <p className="text-xs text-slate-500">{u.email}{u.phone && ` · ${u.phone}`}</p>
                    </td>
                    <td className="px-4 py-2.5">
                      {canRoles && !self ? (
                        <select className="input h-8 w-auto py-0 text-sm" value={u.roleId} disabled={busy} onChange={(e) => setRole.mutate({ id: u.userId, role: Number(e.target.value) })}>
                          {(roles.data ?? []).map((r) => <option key={r.roleId} value={r.roleId}>{r.roleName}</option>)}
                        </select>
                      ) : u.roleName}
                    </td>
                    <td className="px-4 py-2.5 text-right tabular-nums">{u.houseCount}</td>
                    <td className="whitespace-nowrap px-4 py-2.5 text-xs">{u.lastLogin ? fmtDateTime(u.lastLogin) : "never"}</td>
                    <td className="px-4 py-2.5">
                      <span className={`badge ${u.isActive ? "bg-brand-100 text-brand-800" : "bg-slate-200 text-slate-600"}`}>{u.isActive ? "Active" : "Deactivated"}</span>
                    </td>
                    <td className="px-4 py-2.5 text-right">
                      {busy ? <Spinner className="ml-auto h-4 w-4" /> : !self && (
                        u.isActive ? (
                          <button className="btn-ghost h-8 text-xs text-rose-600" onClick={() => window.confirm(`Deactivate ${u.fullName}? They will not be able to sign in.`) && setActive.mutate({ id: u.userId, active: false })}>
                            <UserX className="h-4 w-4" /> Deactivate
                          </button>
                        ) : (
                          <button className="btn-ghost h-8 text-xs" onClick={() => setActive.mutate({ id: u.userId, active: true })}><UserCheck className="h-4 w-4" /> Activate</button>
                        )
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      <CreateUserModal
        open={creating}
        roles={(roles.data ?? []).map((r) => ({ id: r.roleId, name: r.roleName }))}
        onClose={() => setCreating(false)}
        onCreated={(name) => { setCreating(false); setNotice({ kind: "success", text: `${name} can now sign in.` }); refresh(); }}
      />
    </>
  );
}

function CreateUserModal({ open, roles, onClose, onCreated }: { open: boolean; roles: { id: number; name: string }[]; onClose: () => void; onCreated: (name: string) => void }) {
  const empty: CreateUserRequest = { fullName: "", email: "", phone: "", password: "", roleId: 0 };
  const [form, setForm] = useState<CreateUserRequest>(empty);
  useEffect(() => { if (open) setForm({ ...empty, roleId: roles.find((r) => r.name === "Homeowner")?.id ?? roles[0]?.id ?? 0 }); }, [open]); // eslint-disable-line react-hooks/exhaustive-deps
  const create = useMutation({ mutationFn: () => userApi.create({ ...form, phone: form.phone?.trim() || undefined }), onSuccess: (u) => onCreated(u.fullName) });

  function submit(e: FormEvent) { e.preventDefault(); create.mutate(); }

  return (
    <Modal
      open={open}
      onClose={() => { onClose(); create.reset(); }}
      title="New user"
      footer={<>
        <button className="btn-secondary" onClick={onClose}>Cancel</button>
        <button className="btn-primary" form="user-form" disabled={create.isPending}>{create.isPending && <Spinner className="h-4 w-4 text-white" />} Create account</button>
      </>}
    >
      <form id="user-form" onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
        {create.error && <div className="sm:col-span-2"><Banner>{create.error.message}</Banner></div>}
        <div className="sm:col-span-2"><Field label="Full name"><input className="input" required maxLength={100} value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} /></Field></div>
        <Field label="Email"><input className="input" type="email" required maxLength={150} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} /></Field>
        <Field label="Phone (optional)"><input className="input" value={form.phone ?? ""} onChange={(e) => setForm({ ...form, phone: e.target.value })} /></Field>
        <Field label="Initial password" hint="At least 8 characters, with a letter and a digit. Share it with the user privately.">
          <input className="input" type="password" required minLength={8} autoComplete="new-password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
        </Field>
        <Field label="Role">
          <select className="input" value={form.roleId} onChange={(e) => setForm({ ...form, roleId: Number(e.target.value) })}>
            {roles.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}
          </select>
        </Field>
      </form>
    </Modal>
  );
}
