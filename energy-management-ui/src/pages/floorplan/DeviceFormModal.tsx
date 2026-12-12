import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useQuery } from "@tanstack/react-query";
import { catalogueApi } from "../../api/endpoints";
import { energyClasses, type Device, type Outlet, type UpdateDeviceRequest } from "../../api/types";
import { Banner, Field, Modal, Spinner } from "../../components/ui";
import { fmtNum } from "../../lib/format";

export interface NewDevice {
  templateId: number;
  deviceName: string;
  brand?: string;
  energyClass?: string;
  outletId?: number;
}

/** Add an appliance from the catalogue (power values come from the model) or edit one. */
export function DeviceFormModal({ open, device, outlets, defaultOutletId, busy, error, onClose, onCreate, onUpdate }: {
  open: boolean;
  device?: Device | null;
  outlets: Outlet[];
  defaultOutletId?: number | null;
  busy: boolean;
  error?: string | null;
  onClose: () => void;
  onCreate: (body: NewDevice) => void;
  onUpdate: (id: number, body: UpdateDeviceRequest) => void;
}) {
  const { data: categories = [] } = useQuery({ queryKey: ["categories"], queryFn: catalogueApi.categories });
  const { data: templates = [] } = useQuery({ queryKey: ["templates"], queryFn: () => catalogueApi.templates() });
  const [categoryId, setCategoryId] = useState<number | "">("");
  const [create, setCreate] = useState<NewDevice>({ templateId: 0, deviceName: "" });
  const [edit, setEdit] = useState<UpdateDeviceRequest | null>(null);

  useEffect(() => {
    if (!open) return;
    if (device) {
      setEdit({
        deviceName: device.deviceName, brand: device.brand ?? "", energyClass: device.energyClass ?? "", ratedPowerW: device.ratedPowerW,
        standbyPowerW: device.standbyPowerW, avgDailyHours: device.avgDailyHours, isShiftable: device.isShiftable, isPortable: device.isPortable, isActive: device.isActive,
      });
    } else {
      setCategoryId("");
      setCreate({ templateId: 0, deviceName: "", energyClass: "A", outletId: defaultOutletId ?? undefined });
    }
  }, [open, device, defaultOutletId]);

  const shown = useMemo(() => templates.filter((t) => categoryId === "" || t.categoryId === categoryId), [templates, categoryId]);
  const template = templates.find((t) => t.templateId === create.templateId);

  function submit(e: FormEvent) {
    e.preventDefault();
    if (device && edit) onUpdate(device.deviceId, { ...edit, brand: edit.brand || null, energyClass: edit.energyClass || null });
    else onCreate({ ...create, brand: create.brand || undefined, energyClass: create.energyClass || undefined });
  }

  const footer = (
    <>
      <button className="btn-secondary" onClick={onClose}>Cancel</button>
      <button className="btn-primary" form="device-form" disabled={busy || (!device && !create.templateId)}>
        {busy && <Spinner className="h-4 w-4 text-white" />} {device ? "Save" : "Add appliance"}
      </button>
    </>
  );

  return (
    <Modal open={open} onClose={onClose} wide title={device ? `Edit ${device.deviceName}` : "Add an appliance"} footer={footer}>
      <form id="device-form" onSubmit={submit} className="space-y-4">
        {error && <Banner>{error}</Banner>}
        {!device ? (
          <>
            <div className="grid gap-4 sm:grid-cols-2">
              <Field label="Category">
                <select className="input" value={categoryId} onChange={(e) => setCategoryId(e.target.value ? Number(e.target.value) : "")}>
                  <option value="">All categories</option>
                  {categories.map((c) => <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>)}
                </select>
              </Field>
              <Field label="Catalogue model">
                <select
                  className="input"
                  required
                  value={create.templateId || ""}
                  onChange={(e) => {
                    const t = templates.find((x) => x.templateId === Number(e.target.value));
                    setCreate({ ...create, templateId: Number(e.target.value), deviceName: t?.templateName ?? "" });
                  }}
                >
                  <option value="">Choose…</option>
                  {shown.map((t) => <option key={t.templateId} value={t.templateId}>{t.templateName}</option>)}
                </select>
              </Field>
            </div>
            {template && (
              <div className="grid grid-cols-2 gap-2 rounded-lg bg-slate-50 p-3 text-xs text-slate-600 sm:grid-cols-4">
                <span>Power <b className="text-slate-900">{fmtNum(template.ratedPowerW)} W</b></span>
                <span>Standby <b className="text-slate-900">{fmtNum(template.standbyPowerW, 1)} W</b></span>
                <span>Use <b className="text-slate-900">{fmtNum(template.avgDailyHours, 1)} h/day</b></span>
                <span>{template.isShiftable ? "Shiftable" : "Not shiftable"}{template.isPortable ? " · portable" : ""}</span>
              </div>
            )}
            <div className="grid gap-4 sm:grid-cols-3">
              <Field label="Name"><input className="input" required maxLength={100} value={create.deviceName} onChange={(e) => setCreate({ ...create, deviceName: e.target.value })} /></Field>
              <Field label="Brand (optional)"><input className="input" maxLength={60} value={create.brand ?? ""} onChange={(e) => setCreate({ ...create, brand: e.target.value })} /></Field>
              <Field label="Energy class">
                <select className="input" value={create.energyClass ?? ""} onChange={(e) => setCreate({ ...create, energyClass: e.target.value })}>
                  <option value="">Unknown</option>
                  {energyClasses.map((c) => <option key={c}>{c}</option>)}
                </select>
              </Field>
            </div>
            <Field label="Plug into">
              <select className="input" value={create.outletId ?? ""} onChange={(e) => setCreate({ ...create, outletId: e.target.value ? Number(e.target.value) : undefined })}>
                <option value="">Not plugged in yet</option>
                {outlets.filter((o) => o.isActive).map((o) => (
                  <option key={o.outletId} value={o.outletId}>
                    {o.roomName} · {o.outletName}{o.outletType !== "LightingCircuit" && o.connectedDevices.length > 0 ? ` (in use by ${o.connectedDevices[0].deviceName})` : ""}
                  </option>
                ))}
              </select>
            </Field>
          </>
        ) : edit && (
          <div className="grid gap-4 sm:grid-cols-3">
            <Field label="Name"><input className="input" required maxLength={100} value={edit.deviceName} onChange={(e) => setEdit({ ...edit, deviceName: e.target.value })} /></Field>
            <Field label="Brand"><input className="input" maxLength={60} value={edit.brand ?? ""} onChange={(e) => setEdit({ ...edit, brand: e.target.value })} /></Field>
            <Field label="Energy class">
              <select className="input" value={edit.energyClass ?? ""} onChange={(e) => setEdit({ ...edit, energyClass: e.target.value })}>
                <option value="">Unknown</option>
                {energyClasses.map((c) => <option key={c}>{c}</option>)}
              </select>
            </Field>
            <Field label="Rated power (W)"><input className="input" type="number" min={1} value={edit.ratedPowerW} onChange={(e) => setEdit({ ...edit, ratedPowerW: Number(e.target.value) })} /></Field>
            <Field label="Standby (W)"><input className="input" type="number" min={0} step="0.1" value={edit.standbyPowerW} onChange={(e) => setEdit({ ...edit, standbyPowerW: Number(e.target.value) })} /></Field>
            <Field label="Use (hours/day)"><input className="input" type="number" min={0} max={24} step="0.1" value={edit.avgDailyHours} onChange={(e) => setEdit({ ...edit, avgDailyHours: Number(e.target.value) })} /></Field>
            <div className="flex flex-wrap gap-5 text-sm sm:col-span-3">
              {(["isShiftable", "isPortable", "isActive"] as const).map((k) => (
                <label key={k} className="flex items-center gap-2">
                  <input type="checkbox" className="accent-brand-600" checked={edit[k]} onChange={(e) => setEdit({ ...edit, [k]: e.target.checked })} />
                  {{ isShiftable: "Can run at other hours", isPortable: "Portable", isActive: "Active" }[k]}
                </label>
              ))}
            </div>
          </div>
        )}
      </form>
    </Modal>
  );
}
