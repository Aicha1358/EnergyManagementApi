import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Area, AreaChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { Calculator, FolderOpen, MoonStar, Plus, Receipt, RefreshCw, Replace, Save, Timer, Trash2, TrendingDown, X, type LucideIcon } from "lucide-react";
import { catalogueApi, deviceApi, tariffApi, whatIfApi } from "../../api/endpoints";
import type { WhatIfAction, WhatIfActionType, WhatIfResult } from "../../api/types";
import { axisProps, chartColors, ChartTooltip } from "../../components/charts";
import { NoHouse } from "../../components/NoHouse";
import { SimulationPicker, useConsumptionQuery } from "../../components/SimulationPicker";
import { Banner, ConfirmButton, EmptyState, Field, KpiCard, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDateTime, fmtKwh, fmtNum, fmtPercent, fmtTl } from "../../lib/format";

const actionInfo: Record<WhatIfActionType, { label: string; hint: string; icon: LucideIcon }> = {
  ShiftToNight: { label: "Run at night", hint: "Start a shiftable appliance in the cheap night period", icon: MoonStar },
  ReduceUsage: { label: "Use less", hint: "Fewer hours a day", icon: Timer },
  ReplaceDevice: { label: "Replace appliance", hint: "A more efficient catalogue model", icon: Replace },
  ChangeTariff: { label: "Change tariff", hint: "Price the same use with another tariff", icon: RefreshCw },
};

const newAction = (type: WhatIfActionType): WhatIfAction => ({
  actionType: type,
  newStartHour: type === "ShiftToNight" ? 22 : null,
  hoursReduced: type === "ReduceUsage" ? 1 : null,
});

const hourLabel = (h: number) => `${String(h).padStart(2, "0")}:00`;

export function WhatIfPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const qc = useQueryClient();
  const [query, setQuery] = useConsumptionQuery(houseId);
  const [actions, setActions] = useState<WhatIfAction[]>([newAction("ShiftToNight")]);
  const [result, setResult] = useState<WhatIfResult | null>(null);
  const [scenarioName, setScenarioName] = useState("");

  const devices = useQuery({ queryKey: ["devices", houseId], queryFn: () => deviceApi.byHouse(houseId!), enabled: !!houseId });
  const templates = useQuery({ queryKey: ["templates"], queryFn: () => catalogueApi.templates() });
  const tariffs = useQuery({ queryKey: ["tariffs"], queryFn: tariffApi.all });
  const saved = useQuery({ queryKey: ["whatif", houseId], queryFn: () => whatIfApi.byHouse(houseId!), enabled: !!houseId });

  const calculate = useMutation({ mutationFn: () => whatIfApi.calculate(houseId!, actions, query), onSuccess: setResult });
  const save = useMutation({
    mutationFn: () => whatIfApi.save(houseId!, scenarioName.trim(), actions, query),
    onSuccess: (r) => { setResult(r); setScenarioName(""); qc.invalidateQueries({ queryKey: ["whatif", houseId] }); },
  });
  const remove = useMutation({ mutationFn: (id: number) => whatIfApi.remove(id), onSuccess: () => qc.invalidateQueries({ queryKey: ["whatif", houseId] }) });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (devices.isLoading) return <PageLoader />;

  const deviceList = (devices.data ?? []).filter((d) => d.isActive);
  const update = (i: number, patch: Partial<WhatIfAction>) => {
    setActions((a) => a.map((x, k) => (k === i ? { ...x, ...patch } : x)));
    setResult(null);
  };
  const open = (s: WhatIfResult) => {
    setActions(s.actions.map(({ actionType, deviceId, newStartHour, hoursReduced, newTemplateId, newTariffId }) => ({ actionType, deviceId, newStartHour, hoursReduced, newTemplateId, newTariffId })));
    setQuery({ simulationId: s.baseSimulationId });
    setResult(s);
  };
  const error = calculate.error ?? save.error;

  const hourly = result?.baselineKwhByHour && result.resultKwhByHour
    ? result.baselineKwhByHour.map((b, h) => ({ hour: h, baseline: b, result: result.resultKwhByHour![h] }))
    : null;

  return (
    <>
      <PageHeader
        title="What if?"
        subtitle={<>Combine changes and see what the last month of {house.houseName} would have cost with them</>}
        actions={<SimulationPicker houseId={house.houseId} current={query.simulationId ? { simulationId: query.simulationId } : result ? { simulationId: result.baseSimulationId } : undefined} onChange={(q) => { setQuery(q); setResult(null); }} showDate={false} />}
      />

      <div className="grid gap-5 xl:grid-cols-[420px_minmax(0,1fr)]">
        <div className="space-y-5">
          <div className="card p-5">
            <h2 className="mb-4 font-semibold">Changes</h2>
            {deviceList.length === 0 ? (
              <p className="text-sm text-slate-500">Add appliances on the floor plan first.</p>
            ) : (
              <ul className="space-y-3">
                {actions.map((a, i) => {
                  const device = deviceList.find((d) => d.deviceId === a.deviceId);
                  const Icon = actionInfo[a.actionType].icon;
                  return (
                    <li key={i} className="rounded-xl border border-slate-200 p-3">
                      <div className="mb-3 flex items-center gap-2">
                        <span className="rounded-lg bg-brand-50 p-1.5 text-brand-700"><Icon className="h-4 w-4" /></span>
                        <select className="input h-9 flex-1 py-0" value={a.actionType} onChange={(e) => update(i, newAction(e.target.value as WhatIfActionType))}>
                          {(Object.keys(actionInfo) as WhatIfActionType[]).map((t) => <option key={t} value={t}>{actionInfo[t].label}</option>)}
                        </select>
                        {actions.length > 1 && (
                          <button className="btn-ghost h-9 px-2" title="Remove" onClick={() => { setActions((x) => x.filter((_, k) => k !== i)); setResult(null); }}><X className="h-4 w-4" /></button>
                        )}
                      </div>
                      <div className="grid gap-3 sm:grid-cols-2">
                        {a.actionType !== "ChangeTariff" && (
                          <div className={a.actionType === "ReplaceDevice" ? "sm:col-span-2" : ""}>
                            <Field label="Appliance">
                              <select className="input" value={a.deviceId ?? ""} onChange={(e) => update(i, { deviceId: e.target.value ? Number(e.target.value) : null, newTemplateId: null })}>
                                <option value="">Choose…</option>
                                {deviceList
                                  .filter((d) => a.actionType !== "ShiftToNight" || d.isShiftable)
                                  .map((d) => <option key={d.deviceId} value={d.deviceId}>{d.deviceName} · {fmtNum(d.ratedPowerW)} W{d.energyClass ? ` · ${d.energyClass}` : ""}</option>)}
                              </select>
                            </Field>
                          </div>
                        )}
                        {a.actionType === "ShiftToNight" && (
                          <Field label="Start at">
                            <select className="input" value={a.newStartHour ?? 22} onChange={(e) => update(i, { newStartHour: Number(e.target.value) })}>
                              {[22, 23, 0, 1, 2, 3, 4, 5].map((h) => <option key={h} value={h}>{hourLabel(h)}</option>)}
                            </select>
                          </Field>
                        )}
                        {a.actionType === "ReduceUsage" && (
                          <Field label="Hours less a day" hint={device ? `now ${fmtNum(device.avgDailyHours, 1)} h/day` : undefined}>
                            <input className="input" type="number" min={0.5} max={24} step={0.5} value={a.hoursReduced ?? ""} onChange={(e) => update(i, { hoursReduced: e.target.value ? Number(e.target.value) : null })} />
                          </Field>
                        )}
                        {a.actionType === "ReplaceDevice" && (
                          <div className="sm:col-span-2">
                            <Field label="New model">
                              <select className="input" value={a.newTemplateId ?? ""} disabled={!device} onChange={(e) => update(i, { newTemplateId: e.target.value ? Number(e.target.value) : null })}>
                                <option value="">{device ? "Choose…" : "Choose an appliance first"}</option>
                                {(templates.data ?? []).filter((t) => device && t.categoryId === device.categoryId).map((t) => (
                                  <option key={t.templateId} value={t.templateId}>{t.templateName} · {fmtNum(t.ratedPowerW)} W · standby {fmtNum(t.standbyPowerW, 1)} W</option>
                                ))}
                              </select>
                            </Field>
                          </div>
                        )}
                        {a.actionType === "ChangeTariff" && (
                          <div className="sm:col-span-2">
                            <Field label="Tariff">
                              <select className="input" value={a.newTariffId ?? ""} onChange={(e) => update(i, { newTariffId: e.target.value ? Number(e.target.value) : null })}>
                                <option value="">Choose…</option>
                                {(tariffs.data ?? []).map((t) => <option key={t.tariffId} value={t.tariffId}>{t.tariffName}{t.tariffId === house.tariffId ? " (current)" : ""}</option>)}
                              </select>
                            </Field>
                          </div>
                        )}
                      </div>
                      <p className="mt-2 text-xs text-slate-400">{actionInfo[a.actionType].hint}</p>
                    </li>
                  );
                })}
              </ul>
            )}
            <div className="mt-4 flex flex-wrap gap-2">
              <button className="btn-secondary" onClick={() => { setActions((a) => [...a, newAction("ReduceUsage")]); setResult(null); }} disabled={actions.length >= 10}>
                <Plus className="h-4 w-4" /> Add change
              </button>
              <button className="btn-primary ml-auto" onClick={() => calculate.mutate()} disabled={calculate.isPending || deviceList.length === 0}>
                {calculate.isPending ? <Spinner className="h-4 w-4 text-white" /> : <Calculator className="h-4 w-4" />} Calculate
              </button>
            </div>
          </div>

          <div className="card p-5">
            <h2 className="mb-3 font-semibold">Saved scenarios</h2>
            {(saved.data ?? []).length === 0 ? (
              <p className="text-sm text-slate-500">Calculate a set of changes and save it to compare later.</p>
            ) : (
              <ul className="divide-y divide-slate-100">
                {saved.data!.map((s) => (
                  <li key={s.scenarioId} className="flex items-center justify-between gap-3 py-2.5">
                    <button className="min-w-0 text-left" onClick={() => open(s)}>
                      <span className="block truncate text-sm font-medium">{s.scenarioName}</span>
                      <span className="block text-xs text-slate-500">{s.actions.length} changes · saves {fmtTl(s.savingTl)} · {s.createdAt && fmtDateTime(s.createdAt)}</span>
                    </button>
                    <div className="flex shrink-0">
                      <button className="btn-ghost h-8 px-2" title="Open" onClick={() => open(s)}><FolderOpen className="h-4 w-4" /></button>
                      <ConfirmButton label={<Trash2 className="h-4 w-4 text-rose-600" />} confirmLabel="Delete this scenario?" className="btn-ghost h-8 px-2" onConfirm={() => remove.mutate(s.scenarioId!)} />
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        <div className="space-y-5">
          {error && <Banner>{error.message}</Banner>}
          {!result ? (
            <div className="card">
              <EmptyState icon={<Calculator className="h-6 w-6" />} title="No result yet" text="Pick one or more changes and press Calculate. The last month of the simulation is replayed with them, hour by hour." />
            </div>
          ) : (
            <>
              {result.scenarioName && <p className="text-sm text-slate-500">Scenario <b className="text-slate-800">{result.scenarioName}</b></p>}
              <div className="grid gap-4 sm:grid-cols-3">
                <KpiCard label="Now" value={fmtTl(result.baselineCostTl)} sub={fmtKwh(result.baselineKwh)} icon={<Receipt className="h-5 w-5" />} tone="sky" />
                <KpiCard label="With the changes" value={fmtTl(result.resultCostTl)} sub={fmtKwh(result.resultKwh)} icon={<Receipt className="h-5 w-5" />} tone="violet" />
                <KpiCard label="Saving per month" value={fmtTl(result.savingTl)} sub={`${fmtPercent(result.savingPercentTl)} · ${fmtKwh(result.savingKwh)}`} icon={<TrendingDown className="h-5 w-5" />} />
              </div>

              <div className="card p-5">
                <h2 className="mb-3 font-semibold">Saving by change</h2>
                <ul className="space-y-2">
                  {result.actions.map((a, i) => {
                    const Icon = actionInfo[a.actionType].icon;
                    const detail =
                      a.actionType === "ShiftToNight" ? `${a.deviceName} from ${hourLabel(a.newStartHour ?? 22)}` :
                      a.actionType === "ReduceUsage" ? `${a.deviceName}, ${fmtNum(a.hoursReduced, 1)} h less a day` :
                      a.actionType === "ReplaceDevice" ? `${a.deviceName} → ${a.newTemplateName}` : `Switch to ${a.newTariffName}`;
                    const alreadyThere = a.actionType === "ShiftToNight" && Math.abs(a.savingTl) < 0.01;
                    return (
                      <li key={i} className="rounded-lg bg-slate-50 px-3 py-2.5">
                        <div className="flex items-center justify-between gap-3">
                          <span className="flex min-w-0 items-center gap-2 text-sm"><Icon className="h-4 w-4 shrink-0 text-brand-700" /><span className="truncate">{detail}</span></span>
                          <span className={`whitespace-nowrap text-sm font-semibold tabular-nums ${a.savingTl >= 0 ? "text-brand-700" : "text-rose-600"}`}>
                            {a.savingTl >= 0 ? "−" : "+"}{fmtTl(Math.abs(a.savingTl))} <span className="font-normal text-slate-400">· {fmtKwh(Math.abs(a.savingKwh))}</span>
                          </span>
                        </div>
                        {alreadyThere && (
                          <p className="mt-1.5 text-xs text-slate-500">
                            No change: in this simulation the {a.deviceName?.toLowerCase()} already runs in the same price period
                            (the Saving scenario moves shiftable appliances to the night). Pick a Normal, Winter, Summer or Holiday simulation to see the effect.
                          </p>
                        )}
                      </li>
                    );
                  })}
                </ul>
                <p className="mt-2 text-xs text-slate-400">Changes are applied together, so the total can differ from the sum of the rows.</p>
              </div>

              {hourly && (
                <div className="card p-5">
                  <h2 className="mb-4 font-semibold">Use by hour · average day</h2>
                  <div className="h-64">
                    <ResponsiveContainer>
                      <AreaChart data={hourly}>
                        <CartesianGrid vertical={false} stroke={chartColors.grid} />
                        <XAxis dataKey="hour" {...axisProps} tickFormatter={(h: number) => String(h).padStart(2, "0")} interval={1} />
                        <YAxis {...axisProps} width={36} />
                        <Tooltip
                          content={({ active, payload }) => {
                            const p = payload?.[0]?.payload as { hour: number; baseline: number; result: number } | undefined;
                            return p ? <ChartTooltip active={active} label={`${hourLabel(p.hour)}–${hourLabel((p.hour + 1) % 24)}`} rows={[
                              { name: "Now", value: fmtKwh(p.baseline, 2), color: chartColors.sky },
                              { name: "With changes", value: fmtKwh(p.result, 2), color: chartColors.brand },
                            ]} /> : null;
                          }}
                        />
                        <Legend iconType="circle" wrapperStyle={{ fontSize: 12 }} />
                        <Area type="monotone" dataKey="baseline" name="Now" stroke={chartColors.sky} fill={chartColors.sky} fillOpacity={0.12} strokeWidth={2} />
                        <Area type="monotone" dataKey="result" name="With changes" stroke={chartColors.brand} fill={chartColors.brand} fillOpacity={0.18} strokeWidth={2} />
                      </AreaChart>
                    </ResponsiveContainer>
                  </div>
                </div>
              )}

              {!result.scenarioId && (
                <div className="card flex flex-wrap items-end gap-3 p-5">
                  <div className="min-w-60 flex-1">
                    <Field label="Save as scenario"><input className="input" maxLength={100} placeholder="e.g. Night washing + new fridge" value={scenarioName} onChange={(e) => setScenarioName(e.target.value)} /></Field>
                  </div>
                  <button className="btn-primary" disabled={!scenarioName.trim() || save.isPending} onClick={() => save.mutate()}>
                    {save.isPending ? <Spinner className="h-4 w-4 text-white" /> : <Save className="h-4 w-4" />} Save
                  </button>
                </div>
              )}
            </>
          )}
        </div>
      </div>
    </>
  );
}
