import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { CheckCircle2, Clock, PlayCircle, Trash2, XCircle } from "lucide-react";
import { simulationApi } from "../../api/endpoints";
import type { ScenarioType, SimulationStatus } from "../../api/types";
import { NoHouse } from "../../components/NoHouse";
import { Banner, ConfirmButton, Field, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtDateTime, fmtKwh, fmtNum, fmtTl, toIsoDate, words } from "../../lib/format";
import { DateInput } from "../../components/pickers";

const scenarios: { value: ScenarioType; text: string }[] = [
  { value: "Normal", text: "Typical daily life" },
  { value: "Winter", text: "Cold days, more heating and lighting" },
  { value: "Summer", text: "Hot days, air conditioning" },
  { value: "Holiday", text: "Nobody home, only always-on appliances" },
  { value: "Saving", text: "Careful use, fewer hours and less standby" },
];

/** Same limit as the API (SimulationLimits.MaxPerHouse). */
const maxSimulations = 10;

/** Same limit as the API (SimulationLimits.DaysAroundToday): from 15 days before today to 15 days after. */
const daysAroundToday = 15;
const shiftDays = (date: Date, days: number) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);

const statusStyle: Record<SimulationStatus, { cls: string; icon: typeof Clock }> = {
  Pending: { cls: "bg-slate-100 text-slate-600", icon: Clock },
  Running: { cls: "bg-sky-50 text-sky-700", icon: Clock },
  Completed: { cls: "bg-emerald-50 text-emerald-700", icon: CheckCircle2 },
  Failed: { cls: "bg-rose-50 text-rose-700", icon: XCircle },
};

export function SimulationsPage() {
  const { house, loading } = useHouse();
  const queryClient = useQueryClient();
  const today = new Date();
  const earliest = toIsoDate(shiftDays(today, -daysAroundToday));
  const latest = toIsoDate(shiftDays(today, daysAroundToday));
  const [form, setForm] = useState({
    startDate: earliest,
    endDate: toIsoDate(today),
    scenario: "Normal" as ScenarioType,
    includeUnidentifiedLoads: true,
  });

  const houseId = house?.houseId;
  const list = useQuery({ queryKey: ["simulations", houseId], queryFn: () => simulationApi.byHouse(houseId!), enabled: !!houseId });
  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ["simulations", houseId] });
    queryClient.invalidateQueries({ queryKey: ["dashboard", houseId] });
    queryClient.invalidateQueries({ queryKey: ["alerts", houseId] });
  };
  const run = useMutation({ mutationFn: simulationApi.run, onSuccess: invalidate });
  const remove = useMutation({ mutationFn: simulationApi.remove, onSuccess: invalidate });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  const count = list.data?.length ?? 0;
  const full = count >= maxSimulations;

  function submit(e: FormEvent) {
    e.preventDefault();
    run.mutate({ houseId: houseId!, ...form });
  }

  return (
    <>
      <PageHeader title="Simulation" subtitle={`Generate hourly readings for ${house.houseName} from its appliances, the weather and a scenario.`} />
      <div className="grid gap-6 lg:grid-cols-5">
        <form onSubmit={submit} className="card space-y-4 p-5 lg:col-span-2">
          <h2 className="font-semibold text-slate-900">New simulation</h2>
          <div className="grid grid-cols-2 gap-3">
            <Field label="From"><DateInput className="w-full" min={earliest} max={latest} value={form.startDate} onChange={(d) => setForm({ ...form, startDate: d, endDate: form.endDate < d ? d : form.endDate })} /></Field>
            <Field label="To"><DateInput className="w-full" min={form.startDate} max={latest} value={form.endDate} onChange={(d) => setForm({ ...form, endDate: d })} /></Field>
          </div>
          <p className="-mt-2 text-xs text-slate-400">From 15 days before today to 15 days after. Past days use observed temperatures, future days the weather forecast.</p>
          <div>
            <span className="label">Scenario</span>
            <div className="space-y-2">
              {scenarios.map((s) => (
                <label key={s.value} className={`flex cursor-pointer items-start gap-3 rounded-lg border p-3 transition ${form.scenario === s.value ? "border-brand-500 bg-brand-50/50" : "border-slate-200 hover:border-slate-300"}`}>
                  <input type="radio" className="mt-0.5 accent-brand-600" checked={form.scenario === s.value} onChange={() => setForm({ ...form, scenario: s.value })} />
                  <span>
                    <span className="block text-sm font-medium text-slate-800">{words(s.value)}</span>
                    <span className="block text-xs text-slate-500">{s.text}</span>
                  </span>
                </label>
              ))}
            </div>
          </div>
          <label className="flex items-start gap-3 text-sm">
            <input type="checkbox" className="mt-0.5 accent-brand-600" checked={form.includeUnidentifiedLoads} onChange={(e) => setForm({ ...form, includeUnidentifiedLoads: e.target.checked })} />
            <span>
              <span className="font-medium text-slate-800">Occasional unknown loads</span>
              <span className="block text-xs text-slate-500">Something unregistered is sometimes plugged into empty free outlets (for device detection).</span>
            </span>
          </label>
          {run.error && <Banner>{(run.error as Error).message}</Banner>}
          {run.isSuccess && (
            <Banner kind="success">
              {fmtNum(run.data.readingCount)} readings generated, {fmtKwh(run.data.totalKwh)} in total. <Link to="/dashboard" className="font-medium underline">Open the dashboard</Link>
            </Banner>
          )}
          {full && <Banner>This house already keeps {maxSimulations} simulations. Delete an older one to run a new one.</Banner>}
          <button className="btn-primary w-full" disabled={run.isPending || full}>
            {run.isPending ? <Spinner className="h-4 w-4 text-white" /> : <PlayCircle className="h-4 w-4" />}
            {run.isPending ? "Simulating…" : "Run simulation"}
          </button>
        </form>

        <div className="card overflow-hidden lg:col-span-3">
          <div className="flex items-baseline justify-between border-b border-slate-100 px-5 py-4">
            <h2 className="font-semibold text-slate-900">Previous simulations</h2>
            <span className={`text-xs tabular-nums ${full ? "font-medium text-rose-600" : "text-slate-400"}`}>{count} of {maxSimulations} · delete old ones with the bin icon</span>
          </div>
          {list.isLoading ? <PageLoader /> : (list.data ?? []).length === 0 ? (
            <p className="px-5 py-10 text-center text-sm text-slate-500">No simulations yet. The newest completed one feeds the dashboard.</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-5 py-2.5 font-medium">Period</th>
                    <th className="px-3 py-2.5 font-medium">Scenario</th>
                    <th className="px-3 py-2.5 font-medium">Status</th>
                    <th className="px-3 py-2.5 text-right font-medium">Use</th>
                    <th className="px-3 py-2.5 text-right font-medium">Cost</th>
                    <th className="px-3 py-2.5" />
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {list.data!.map((s) => {
                    const st = statusStyle[s.status];
                    return (
                      <tr key={s.simulationId} className="hover:bg-slate-50/60">
                        <td className="px-5 py-3">
                          <div className="font-medium text-slate-800">{fmtDate(s.startDate)} – {fmtDate(s.endDate)}</div>
                          <div className="text-xs text-slate-400">created {fmtDateTime(s.createdAt)}</div>
                        </td>
                        <td className="px-3 py-3 text-slate-600">{words(s.scenario)}</td>
                        <td className="px-3 py-3"><span className={`badge gap-1 ${st.cls}`}><st.icon className="h-3 w-3" />{s.status}</span></td>
                        <td className="whitespace-nowrap px-3 py-3 text-right tabular-nums">{fmtKwh(s.totalKwh, 0)}</td>
                        <td className="whitespace-nowrap px-3 py-3 text-right tabular-nums">{fmtTl(s.totalCostTl, 0)}</td>
                        <td className="px-3 py-3 text-right">
                          <ConfirmButton
                            className="btn-ghost p-1.5 text-slate-400 hover:text-rose-600"
                            label={<Trash2 className="h-4 w-4" />}
                            confirmLabel="Delete this simulation and its readings?"
                            busy={remove.isPending && remove.variables === s.simulationId}
                            onConfirm={() => remove.mutate(s.simulationId)}
                          />
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>
    </>
  );
}
