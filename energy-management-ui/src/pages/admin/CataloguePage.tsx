import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Pencil, Plus, Search, Trash2 } from "lucide-react";
import { catalogueAdminApi, catalogueApi } from "../../api/endpoints";
import type { DeviceCategory, DeviceTemplate, SaveTemplateRequest } from "../../api/types";
import { Banner, ConfirmButton, Field, Modal, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { fmtNum } from "../../lib/format";

export function CataloguePage() {
  const qc = useQueryClient();
  const categories = useQuery({ queryKey: ["categories"], queryFn: catalogueApi.categories });
  const templates = useQuery({ queryKey: ["templates"], queryFn: () => catalogueApi.templates() });
  const [categoryId, setCategoryId] = useState<number | "">("");
  const [search, setSearch] = useState("");
  const [editing, setEditing] = useState<{ template: DeviceTemplate | null } | null>(null);
  const [notice, setNotice] = useState<{ kind: "error" | "success"; text: string } | null>(null);

  const remove = useMutation({
    mutationFn: (id: number) => catalogueAdminApi.remove(id),
    onSuccess: () => { setNotice({ kind: "success", text: "Model deleted." }); qc.invalidateQueries({ queryKey: ["templates"] }); },
    onError: (e: Error) => setNotice({ kind: "error", text: e.message }),
  });

  const shown = useMemo(() => {
    const q = search.trim().toLowerCase();
    return (templates.data ?? []).filter((t) => (categoryId === "" || t.categoryId === categoryId) && (!q || t.templateName.toLowerCase().includes(q)));
  }, [templates.data, categoryId, search]);

  if (categories.isLoading || templates.isLoading) return <PageLoader />;

  return (
    <>
      <PageHeader
        title="Device catalogue"
        subtitle="Appliance models with their power signature. Homeowners pick from these, and detection matches unknown loads against them."
        actions={<button className="btn-primary" onClick={() => setEditing({ template: null })}><Plus className="h-4 w-4" /> New model</button>}
      />

      <div className="card mb-5 flex flex-wrap items-end gap-3 p-4">
        <label className="relative min-w-64 flex-1">
          <span className="label">Search</span>
          <Search className="pointer-events-none absolute bottom-2.5 left-3 h-4 w-4 text-slate-400" />
          <input className="input pl-9" placeholder="Model name" value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <label>
          <span className="label">Category</span>
          <select className="input" value={categoryId} onChange={(e) => setCategoryId(e.target.value ? Number(e.target.value) : "")}>
            <option value="">All categories</option>
            {(categories.data ?? []).map((c) => <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>)}
          </select>
        </label>
        <span className="pb-2 text-sm text-slate-500">{shown.length} models</span>
      </div>

      {notice && <div className="mb-4"><Banner kind={notice.kind}>{notice.text}</Banner></div>}

      <div className="card overflow-x-auto">
        <table className="w-full text-sm">
          <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
            <tr>
              <th className="px-4 py-2.5">Model</th><th className="px-4 py-2.5">Category</th>
              <th className="px-4 py-2.5 text-right">Rated</th><th className="px-4 py-2.5 text-right">Signature range</th>
              <th className="px-4 py-2.5 text-right">Standby</th><th className="px-4 py-2.5 text-right">Use/day</th><th className="px-4 py-2.5">Flags</th><th className="px-4 py-2.5" />
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {shown.map((t) => (
              <tr key={t.templateId}>
                <td className="px-4 py-2.5 font-medium">{t.templateName}</td>
                <td className="px-4 py-2.5 text-slate-500">{t.categoryName}</td>
                <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtNum(t.ratedPowerW)} W</td>
                <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums text-slate-500">{fmtNum(t.minPowerW)}–{fmtNum(t.maxPowerW)} W</td>
                <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtNum(t.standbyPowerW, 1)} W</td>
                <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtNum(t.avgDailyHours, 1)} h</td>
                <td className="px-4 py-2.5 text-xs text-slate-500">{[t.isShiftable && "shiftable", t.isPortable && "portable"].filter(Boolean).join(", ") || "–"}</td>
                <td className="whitespace-nowrap px-4 py-2.5 text-right">
                  <button className="btn-ghost h-8 px-2" title="Edit" onClick={() => setEditing({ template: t })}><Pencil className="h-4 w-4" /></button>
                  <ConfirmButton label={<Trash2 className="h-4 w-4 text-rose-600" />} confirmLabel={`Delete ${t.templateName}?`} className="btn-ghost h-8 px-2" onConfirm={() => remove.mutate(t.templateId)} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <TemplateModal
        open={!!editing}
        template={editing?.template ?? null}
        categories={categories.data ?? []}
        defaultCategoryId={categoryId || undefined}
        onClose={() => setEditing(null)}
        onSaved={(name) => { setEditing(null); setNotice({ kind: "success", text: `${name} saved.` }); qc.invalidateQueries({ queryKey: ["templates"] }); }}
      />
    </>
  );
}

function TemplateModal({ open, template, categories, defaultCategoryId, onClose, onSaved }: {
  open: boolean; template: DeviceTemplate | null; categories: DeviceCategory[]; defaultCategoryId?: number; onClose: () => void; onSaved: (name: string) => void;
}) {
  const [form, setForm] = useState<SaveTemplateRequest | null>(null);
  useEffect(() => {
    if (!open) return;
    setForm(template
      ? { categoryId: template.categoryId, templateName: template.templateName, ratedPowerW: template.ratedPowerW, minPowerW: template.minPowerW, maxPowerW: template.maxPowerW, standbyPowerW: template.standbyPowerW, avgDailyHours: template.avgDailyHours, isShiftable: template.isShiftable, isPortable: template.isPortable }
      : { categoryId: defaultCategoryId ?? categories[0]?.categoryId ?? 0, templateName: "", ratedPowerW: 1000, minPowerW: 800, maxPowerW: 1200, standbyPowerW: 1, avgDailyHours: 1, isShiftable: false, isPortable: false });
  }, [open, template]); // eslint-disable-line react-hooks/exhaustive-deps

  const save = useMutation({
    mutationFn: () => (template ? catalogueAdminApi.update(template.templateId, form!) : catalogueAdminApi.create(form!)),
    onSuccess: (t) => onSaved(t.templateName),
  });

  if (!form) return null;
  const num = (k: keyof SaveTemplateRequest) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [k]: Number(e.target.value) });
  const rangeError = form.minPowerW > form.ratedPowerW || form.ratedPowerW > form.maxPowerW ? "The rated power must lie within the signature range." : undefined;
  function submit(e: FormEvent) { e.preventDefault(); if (!rangeError) save.mutate(); }

  return (
    <Modal
      open={open}
      wide
      onClose={() => { onClose(); save.reset(); }}
      title={template ? `Edit ${template.templateName}` : "New catalogue model"}
      footer={<>
        <button className="btn-secondary" onClick={onClose}>Cancel</button>
        <button className="btn-primary" form="template-form" disabled={save.isPending || !!rangeError}>{save.isPending && <Spinner className="h-4 w-4 text-white" />} Save</button>
      </>}
    >
      <form id="template-form" onSubmit={submit} className="grid gap-4 sm:grid-cols-3">
        {save.error && <div className="sm:col-span-3"><Banner>{save.error.message}</Banner></div>}
        <div className="sm:col-span-2"><Field label="Model name"><input className="input" required maxLength={100} value={form.templateName} onChange={(e) => setForm({ ...form, templateName: e.target.value })} /></Field></div>
        <Field label="Category">
          <select className="input" value={form.categoryId} onChange={(e) => setForm({ ...form, categoryId: Number(e.target.value) })}>
            {categories.map((c) => <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>)}
          </select>
        </Field>
        <Field label="Rated power (W)" error={rangeError}><input className="input" type="number" min={1} value={form.ratedPowerW} onChange={num("ratedPowerW")} /></Field>
        <Field label="Signature min (W)" hint="Lowest power that still matches"><input className="input" type="number" min={1} value={form.minPowerW} onChange={num("minPowerW")} /></Field>
        <Field label="Signature max (W)" hint="Highest power that still matches"><input className="input" type="number" min={1} value={form.maxPowerW} onChange={num("maxPowerW")} /></Field>
        <Field label="Standby (W)"><input className="input" type="number" min={0} max={500} step="0.1" value={form.standbyPowerW} onChange={num("standbyPowerW")} /></Field>
        <Field label="Typical use (h/day)"><input className="input" type="number" min={0} max={24} step="0.1" value={form.avgDailyHours} onChange={num("avgDailyHours")} /></Field>
        <div className="flex flex-col justify-end gap-2 pb-1 text-sm">
          <label className="flex items-center gap-2"><input type="checkbox" className="accent-brand-600" checked={form.isShiftable} onChange={(e) => setForm({ ...form, isShiftable: e.target.checked })} /> Can run at other hours</label>
          <label className="flex items-center gap-2"><input type="checkbox" className="accent-brand-600" checked={form.isPortable} onChange={(e) => setForm({ ...form, isPortable: e.target.checked })} /> Portable</label>
        </div>
      </form>
    </Modal>
  );
}
