import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Save, Shield, Trash2, Undo2 } from "lucide-react";
import { roleApi } from "../../api/endpoints";
import { useAuth } from "../../auth/AuthContext";
import type { PermissionInfo } from "../../api/types";
import { Banner, ConfirmButton, Field, Modal, PageHeader, PageLoader, Spinner } from "../../components/ui";

const builtIn = ["Admin", "Homeowner"];

/** Permission keys look like "area.action"; group them by area for the checklist. */
const areaOf = (key: string) => key.split(".")[0];
const areaNames: Record<string, string> = {
  profile: "Profile", system: "System", users: "Users", roles: "Roles", catalogue: "Catalogue", houses: "Houses",
  floorplan: "Floor plan", outlets: "Outlets", devices: "Appliances", simulations: "Simulation", dashboard: "Dashboard",
  heatmap: "Heat map", comparison: "Comparison", forecast: "Forecast", recommendations: "Recommendations", whatif: "What if",
  goals: "Goals", reports: "Reports",
};

export function RolesPage() {
  const qc = useQueryClient();
  const auth = useAuth();
  const roles = useQuery({ queryKey: ["roles"], queryFn: roleApi.all });
  const permissions = useQuery({ queryKey: ["permissions"], queryFn: roleApi.permissions });
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [keys, setKeys] = useState<string[]>([]);
  const [creating, setCreating] = useState(false);
  const [notice, setNotice] = useState<{ kind: "error" | "success"; text: string } | null>(null);

  const role = roles.data?.find((r) => r.roleId === selectedId) ?? roles.data?.[0];
  useEffect(() => { if (role) setKeys(role.permissionKeys); }, [role]);

  const refresh = () => qc.invalidateQueries({ queryKey: ["roles"] });
  const save = useMutation({
    mutationFn: () => roleApi.setPermissions(role!.roleId, keys),
    onSuccess: (r) => {
      setNotice({ kind: "success", text: `${r.roleName} now has ${r.permissionKeys.length} permissions. The server applies them at once; signed-in users see the menu change when they return to the app.` });
      refresh();
      // Editing your own role changes your own menu straight away.
      if (r.roleName === auth.user?.roleName) auth.refresh();
    },
    onError: (e: Error) => setNotice({ kind: "error", text: e.message }),
  });
  const remove = useMutation({
    mutationFn: (id: number) => roleApi.remove(id),
    onSuccess: () => { setSelectedId(null); setNotice({ kind: "success", text: "Role deleted." }); refresh(); },
    onError: (e: Error) => setNotice({ kind: "error", text: e.message }),
  });

  if (roles.isLoading || permissions.isLoading || !role) return <PageLoader />;
  const dirty = [...keys].sort().join() !== [...role.permissionKeys].sort().join();
  const groups = Object.entries(
    (permissions.data ?? []).reduce<Record<string, PermissionInfo[]>>((acc, p) => {
      (acc[areaOf(p.permissionKey)] ??= []).push(p);
      return acc;
    }, {}),
  );

  return (
    <>
      <PageHeader
        title="Roles"
        subtitle="What each role may do. Built-in roles can be adjusted but not deleted."
        actions={<button className="btn-primary" onClick={() => setCreating(true)}><Plus className="h-4 w-4" /> New role</button>}
      />
      {notice && <div className="mb-4"><Banner kind={notice.kind}>{notice.text}</Banner></div>}

      <div className="grid gap-5 lg:grid-cols-[280px_minmax(0,1fr)]">
        <ul className="card h-fit divide-y divide-slate-100 overflow-hidden">
          {roles.data!.map((r) => (
            <li key={r.roleId}>
              <button
                className={`flex w-full items-center gap-3 px-4 py-3 text-left hover:bg-slate-50 ${r.roleId === role.roleId ? "bg-brand-50/60" : ""}`}
                onClick={() => { setSelectedId(r.roleId); setNotice(null); }}
              >
                <Shield className={`h-5 w-5 ${r.roleId === role.roleId ? "text-brand-600" : "text-slate-400"}`} />
                <span className="flex-1">
                  <span className="block text-sm font-medium">{r.roleName}</span>
                  <span className="block text-xs text-slate-500">{r.userCount} users · {r.permissionKeys.length} permissions</span>
                </span>
                {builtIn.includes(r.roleName) && <span className="badge bg-slate-100 text-slate-500">built-in</span>}
              </button>
            </li>
          ))}
        </ul>

        <div className="card p-5">
          <div className="mb-4 flex flex-wrap items-center gap-2">
            <h2 className="text-lg font-semibold">{role.roleName}</h2>
            <span className="text-sm text-slate-500">· {keys.length} of {permissions.data?.length} permissions</span>
            <div className="ml-auto flex gap-2">
              {!builtIn.includes(role.roleName) && (
                <ConfirmButton
                  label={<><Trash2 className="h-4 w-4" /> Delete</>}
                  confirmLabel={`Delete the role ${role.roleName}?`}
                  className="btn-ghost text-rose-600"
                  busy={remove.isPending}
                  onConfirm={() => remove.mutate(role.roleId)}
                />
              )}
              {dirty && <button className="btn-ghost" onClick={() => setKeys(role.permissionKeys)}><Undo2 className="h-4 w-4" /> Undo</button>}
              <button className="btn-primary" disabled={!dirty || save.isPending} onClick={() => save.mutate()}>
                {save.isPending ? <Spinner className="h-4 w-4 text-white" /> : <Save className="h-4 w-4" />} Save
              </button>
            </div>
          </div>
          <PermissionGrid groups={groups} keys={keys} onChange={setKeys} />
        </div>
      </div>

      <CreateRoleModal
        open={creating}
        groups={groups}
        onClose={() => setCreating(false)}
        onCreated={(id, name) => { setCreating(false); setSelectedId(id); setNotice({ kind: "success", text: `Role ${name} created.` }); refresh(); }}
      />
    </>
  );
}

type Groups = [string, PermissionInfo[]][];

function PermissionGrid({ groups, keys, onChange }: { groups: Groups; keys: string[]; onChange: (k: string[]) => void }) {
  const toggle = (key: string, on: boolean) => onChange(on ? [...keys, key] : keys.filter((k) => k !== key));
  return (
    <div className="grid gap-3 sm:grid-cols-2">
      {groups.map(([area, items]) => (
        <div key={area} className="rounded-xl border border-slate-200 p-3">
          <p className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-500">{areaNames[area] ?? area}</p>
          {items.map((p) => (
            <label key={p.permissionId} className="flex items-start gap-2 py-1 text-sm">
              <input type="checkbox" className="mt-0.5 accent-brand-600" checked={keys.includes(p.permissionKey)} onChange={(e) => toggle(p.permissionKey, e.target.checked)} />
              <span>
                <span className="block">{p.description ?? p.permissionKey}</span>
                <code className="text-[11px] text-slate-400">{p.permissionKey}</code>
              </span>
            </label>
          ))}
        </div>
      ))}
    </div>
  );
}

function CreateRoleModal({ open, groups, onClose, onCreated }: { open: boolean; groups: Groups; onClose: () => void; onCreated: (id: number, name: string) => void }) {
  const [name, setName] = useState("");
  const [keys, setKeys] = useState<string[]>(["profile.manage"]);
  useEffect(() => { if (open) { setName(""); setKeys(["profile.manage"]); } }, [open]);
  const create = useMutation({ mutationFn: () => roleApi.create(name.trim(), keys), onSuccess: (r) => onCreated(r.roleId, r.roleName) });

  return (
    <Modal
      open={open}
      wide
      onClose={() => { onClose(); create.reset(); }}
      title="New role"
      footer={<>
        <button className="btn-secondary" onClick={onClose}>Cancel</button>
        <button className="btn-primary" disabled={!name.trim() || create.isPending} onClick={() => create.mutate()}>{create.isPending && <Spinner className="h-4 w-4 text-white" />} Create role</button>
      </>}
    >
      <div className="space-y-4">
        {create.error && <Banner>{create.error.message}</Banner>}
        <Field label="Role name"><input className="input" maxLength={50} value={name} onChange={(e) => setName(e.target.value)} placeholder="e.g. Energy advisor" /></Field>
        <PermissionGrid groups={groups} keys={keys} onChange={setKeys} />
      </div>
    </Modal>
  );
}
