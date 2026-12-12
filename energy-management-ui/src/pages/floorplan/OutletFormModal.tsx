import { useEffect, useState, type FormEvent } from "react";
import type { Outlet, OutletType, SaveOutletRequest } from "../../api/types";
import { Banner, Field, Modal, Spinner } from "../../components/ui";

export const outletTypeText: Record<OutletType, { label: string; hint: string }> = {
  FixedAppliance: { label: "Fixed appliance", hint: "A built-in appliance that stays here (fridge, oven, washer)" },
  Free: { label: "Free outlet", hint: "Anything can be plugged in; unknown loads are detected here" },
  LightingCircuit: { label: "Lighting circuit", hint: "Several lamps on one circuit" },
};

export function OutletFormModal({ open, outlet, roomName, busy, error, onClose, onSave }: {
  open: boolean; outlet?: Outlet | null; roomName: string; busy: boolean; error?: string | null; onClose: () => void; onSave: (b: SaveOutletRequest) => void;
}) {
  const [form, setForm] = useState<SaveOutletRequest>({ outletName: "", outletType: "Free", isActive: true });
  useEffect(() => {
    if (open) setForm(outlet ? { outletName: outlet.outletName, outletType: outlet.outletType, isActive: outlet.isActive } : { outletName: "", outletType: "Free", isActive: true });
  }, [open, outlet]);

  function submit(e: FormEvent) {
    e.preventDefault();
    onSave(form);
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      title={outlet ? `Edit ${outlet.outletName}` : `Add an outlet to ${roomName}`}
      footer={
        <>
          <button className="btn-secondary" onClick={onClose}>Cancel</button>
          <button className="btn-primary" form="outlet-form" disabled={busy}>{busy && <Spinner className="h-4 w-4 text-white" />} {outlet ? "Save" : "Add outlet"}</button>
        </>
      }
    >
      <form id="outlet-form" onSubmit={submit} className="space-y-4">
        {error && <Banner>{error}</Banner>}
        <Field label="Name"><input className="input" required maxLength={60} value={form.outletName} onChange={(e) => setForm({ ...form, outletName: e.target.value })} placeholder="e.g. Next to the sofa" /></Field>
        <div>
          <span className="label">Type</span>
          <div className="space-y-2">
            {(Object.keys(outletTypeText) as OutletType[]).map((t) => (
              <label key={t} className={`flex cursor-pointer gap-3 rounded-lg border p-3 ${form.outletType === t ? "border-brand-500 bg-brand-50/50" : "border-slate-200"}`}>
                <input type="radio" className="mt-0.5 accent-brand-600" checked={form.outletType === t} onChange={() => setForm({ ...form, outletType: t })} />
                <span><span className="block text-sm font-medium">{outletTypeText[t].label}</span><span className="block text-xs text-slate-500">{outletTypeText[t].hint}</span></span>
              </label>
            ))}
          </div>
        </div>
        {outlet && (
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" className="accent-brand-600" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Active (measured)
          </label>
        )}
      </form>
    </Modal>
  );
}
