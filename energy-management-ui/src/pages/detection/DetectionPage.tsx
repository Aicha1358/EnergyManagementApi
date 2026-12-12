import { useEffect, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { CheckCircle2, HelpCircle, Plug, Radar, Sparkles } from "lucide-react";
import { ApiError } from "../../api/client";
import { detectionApi, deviceApi, simulationApi } from "../../api/endpoints";
import { energyClasses, type DetectedLoad, type DetectionCandidate } from "../../api/types";
import { NoData, NoHouse } from "../../components/NoHouse";
import { Banner, EmptyState, Field, Modal, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtDay, fmtKwh, fmtNum, words } from "../../lib/format";

interface Target {
  outletId: number;
  outletName: string;
  load: DetectedLoad;
  candidate?: DetectionCandidate;
}

export function DetectionPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const qc = useQueryClient();
  const [simulationId, setSimulationId] = useState<number | undefined>();
  const [target, setTarget] = useState<Target | null>(null);
  const [done, setDone] = useState<string | null>(null);

  useEffect(() => { setSimulationId(undefined); setDone(null); }, [houseId]);

  const simulations = useQuery({ queryKey: ["simulations", houseId], queryFn: () => simulationApi.byHouse(houseId!), enabled: !!houseId });
  const detection = useQuery({
    queryKey: ["detection", houseId, simulationId],
    queryFn: () => detectionApi.get(houseId!, { simulationId }),
    enabled: !!houseId,
    retry: false,
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (detection.isLoading) return <PageLoader />;
  if (detection.error instanceof ApiError && detection.error.status === 404) return <NoData houseName={house.houseName} />;
  const d = detection.data;
  if (!d) return null;
  const completed = (simulations.data ?? []).filter((s) => s.status === "Completed");

  return (
    <>
      <PageHeader
        title="Device detection"
        subtitle={<>Loads measured on free outlets of {house.houseName} between {fmtDate(d.from)} and {fmtDate(d.to)}, matched against the appliance catalogue by power signature.</>}
        actions={
          <select className="input w-auto" value={d.simulationId} onChange={(e) => setSimulationId(Number(e.target.value))}>
            {completed.map((s) => <option key={s.simulationId} value={s.simulationId}>{fmtDate(s.startDate)} – {fmtDate(s.endDate)} · {words(s.scenario)}</option>)}
          </select>
        }
      />

      {done && <div className="mb-4"><Banner kind="success">{done}</Banner></div>}

      {d.outlets.length === 0 ? (
        <div className="card">
          <EmptyState
            icon={<Radar className="h-6 w-6" />}
            title="Nothing unknown found"
            text="Every load in the last 30 days came from a registered appliance. Run a simulation with “Occasional unknown loads” to try detection."
            action={<Link className="btn-secondary" to="/simulations">Go to simulations</Link>}
          />
        </div>
      ) : (
        <div className="space-y-5">
          {d.outlets.map((o) => (
            <section key={o.outletId} className="card p-5">
              <div className="mb-4 flex flex-wrap items-center justify-between gap-2">
                <div className="flex items-center gap-3">
                  <span className="rounded-lg bg-brand-50 p-2 text-brand-700"><Plug className="h-5 w-5" /></span>
                  <div>
                    <h2 className="font-semibold">{o.outletName}</h2>
                    <p className="text-sm text-slate-500">{o.roomName ?? "No room"} · {o.currentDeviceName ? `now: ${o.currentDeviceName}` : "nothing registered here"}</p>
                  </div>
                </div>
              </div>
              <div className="grid gap-4 lg:grid-cols-2">
                {o.loads.map((load, i) => (
                  <div key={i} className="rounded-xl border border-slate-200 p-4">
                    <div className="flex items-start justify-between gap-3">
                      <div>
                        <p className="text-2xl font-bold tabular-nums">{fmtNum(load.avgPowerW)} W</p>
                        <p className="text-xs text-slate-500">
                          {fmtNum(load.minPowerW)}–{fmtNum(load.maxPowerW)} W · {load.days} days · {fmtKwh(load.totalKwh)} · {fmtDay(load.firstSeen)} – {fmtDay(load.lastSeen)}
                        </p>
                      </div>
                      {load.isUnidentified ? <span className="badge bg-amber-100 text-amber-800"><HelpCircle className="h-3.5 w-3.5" /> Unknown</span> : <span className="badge bg-brand-100 text-brand-800"><Sparkles className="h-3.5 w-3.5" /> Matched</span>}
                    </div>
                    {load.candidates.length === 0 ? (
                      <p className="mt-3 rounded-lg bg-amber-50 p-3 text-sm text-amber-800">No catalogue appliance draws this power. You can still register it as one of your appliances.</p>
                    ) : (
                      <ul className="mt-3 space-y-2">
                        {load.candidates.map((c, k) => (
                          <li key={c.templateId} className="flex items-center justify-between gap-3 rounded-lg bg-slate-50 px-3 py-2">
                            <div className="min-w-0">
                              <p className="truncate text-sm font-medium">{c.templateName}{k === 0 && <span className="ml-2 text-xs text-brand-700">best match</span>}</p>
                              <p className="text-xs text-slate-500">{c.categoryName} · typical {fmtNum(c.typicalPowerW)} W ({fmtNum(c.minPowerW)}–{fmtNum(c.maxPowerW)})</p>
                            </div>
                            <div className="flex shrink-0 items-center gap-2">
                              <span className="w-12 text-right text-sm font-semibold tabular-nums">{fmtNum(c.score * 100)}%</span>
                              <button className="btn-secondary h-8 px-3 text-xs" onClick={() => setTarget({ outletId: o.outletId, outletName: o.outletName, load, candidate: c })}>Confirm</button>
                            </div>
                          </li>
                        ))}
                      </ul>
                    )}
                    <button className="mt-2 text-xs text-brand-700 hover:underline" onClick={() => setTarget({ outletId: o.outletId, outletName: o.outletName, load })}>
                      It is one of my existing appliances…
                    </button>
                  </div>
                ))}
              </div>
            </section>
          ))}
        </div>
      )}

      {target && (
        <ConfirmModal
          houseId={house.houseId}
          target={target}
          onClose={() => setTarget(null)}
          onDone={(name) => {
            setTarget(null);
            setDone(`${name} is now plugged into ${target.outletName}. Future use on this outlet counts for it.`);
            qc.invalidateQueries({ queryKey: ["detection", houseId] });
            qc.invalidateQueries({ queryKey: ["devices", houseId] });
            qc.invalidateQueries({ queryKey: ["outlets", houseId] });
          }}
        />
      )}
    </>
  );
}

function ConfirmModal({ houseId, target, onClose, onDone }: { houseId: number; target: Target; onClose: () => void; onDone: (name: string) => void }) {
  const devices = useQuery({ queryKey: ["devices", houseId], queryFn: () => deviceApi.byHouse(houseId), enabled: !target.candidate });
  const [deviceName, setDeviceName] = useState(target.candidate?.templateName ?? "");
  const [energyClass, setEnergyClass] = useState("");
  const [deviceId, setDeviceId] = useState<number | "">("");

  const confirm = useMutation({
    mutationFn: () =>
      detectionApi.confirm(houseId, target.candidate
        ? { outletId: target.outletId, templateId: target.candidate.templateId, deviceName: deviceName || undefined, energyClass: energyClass || undefined }
        : { outletId: target.outletId, deviceId: Number(deviceId) }),
    onSuccess: (device) => onDone(device.deviceName),
  });

  return (
    <Modal
      open
      onClose={onClose}
      title={target.candidate ? `Register as ${target.candidate.templateName}` : "Link to an existing appliance"}
      footer={
        <>
          <button className="btn-secondary" onClick={onClose}>Cancel</button>
          <button className="btn-primary" disabled={confirm.isPending || (!target.candidate && !deviceId)} onClick={() => confirm.mutate()}>
            {confirm.isPending ? <Spinner className="h-4 w-4 text-white" /> : <CheckCircle2 className="h-4 w-4" />} Confirm
          </button>
        </>
      }
    >
      <div className="space-y-4">
        {confirm.error && <Banner>{confirm.error.message}</Banner>}
        <p className="text-sm text-slate-600">
          The {fmtNum(target.load.avgPowerW)} W load on <b>{target.outletName}</b> will be recorded as this appliance, marked as detected by power signature.
        </p>
        {target.candidate ? (
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Name"><input className="input" maxLength={100} value={deviceName} onChange={(e) => setDeviceName(e.target.value)} /></Field>
            <Field label="Energy class">
              <select className="input" value={energyClass} onChange={(e) => setEnergyClass(e.target.value)}>
                <option value="">Unknown</option>
                {energyClasses.map((c) => <option key={c}>{c}</option>)}
              </select>
            </Field>
          </div>
        ) : (
          <Field label="Appliance" hint="It will be unplugged from its current outlet and plugged in here.">
            <select className="input" value={deviceId} onChange={(e) => setDeviceId(e.target.value ? Number(e.target.value) : "")}>
              <option value="">Choose…</option>
              {(devices.data ?? []).filter((x) => x.isActive).map((x) => (
                <option key={x.deviceId} value={x.deviceId}>{x.deviceName} · {fmtNum(x.ratedPowerW)} W{x.currentOutletName ? ` (now on ${x.currentOutletName})` : ""}</option>
              ))}
            </select>
          </Field>
        )}
      </div>
    </Modal>
  );
}
