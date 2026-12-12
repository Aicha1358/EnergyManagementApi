import { useEffect, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { CalendarDays, Download, Gauge, Moon, Receipt, Zap } from "lucide-react";
import { ApiError } from "../../api/client";
import { reportApi, simulationApi } from "../../api/endpoints";
import { NoData, NoHouse } from "../../components/NoHouse";
import { Banner, KpiCard, PageHeader, PageLoader, ProgressBar, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtDateTime, fmtKwh, fmtNum, fmtPercent, fmtTl, monthName, words } from "../../lib/format";
import { recTypeInfo } from "../recommendations/RecommendationsPage";

interface ReportRange {
  simulationId?: number;
  from?: string;
  asOf?: string;
}

export function ReportsPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const [range, setRange] = useState<ReportRange>({});
  useEffect(() => setRange({}), [houseId]);

  const simulations = useQuery({ queryKey: ["simulations", houseId], queryFn: () => simulationApi.byHouse(houseId!), enabled: !!houseId });
  const report = useQuery({
    queryKey: ["report", houseId, range],
    queryFn: () => reportApi.get(houseId!, range),
    enabled: !!houseId,
    retry: false,
  });
  const pdf = useMutation({ mutationFn: () => reportApi.pdf(houseId!, { simulationId: report.data?.simulationId, from: report.data?.from, asOf: report.data?.to }) });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (report.isLoading) return <PageLoader />;
  if (report.error instanceof ApiError && report.error.status === 404) return <NoData houseName={house.houseName} />;
  const r = report.data;
  const completed = (simulations.data ?? []).filter((s) => s.status === "Completed");
  const selected = completed.find((s) => s.simulationId === (r?.simulationId ?? range.simulationId));

  return (
    <>
      <PageHeader
        title="Reports"
        subtitle={<>A summary of {house.houseName} for any period of a simulation, ready to download as PDF</>}
        actions={
          <button className="btn-primary" onClick={() => pdf.mutate()} disabled={!r || pdf.isPending}>
            {pdf.isPending ? <Spinner className="h-4 w-4 text-white" /> : <Download className="h-4 w-4" />} Download PDF
          </button>
        }
      />

      <div className="card mb-5 flex flex-wrap items-end gap-3 p-4">
        <label className="min-w-64 flex-1">
          <span className="label">Simulation</span>
          <select className="input" value={selected?.simulationId ?? ""} onChange={(e) => setRange({ simulationId: Number(e.target.value) })}>
            {completed.map((s) => <option key={s.simulationId} value={s.simulationId}>{fmtDate(s.startDate)} – {fmtDate(s.endDate)} · {words(s.scenario)}</option>)}
          </select>
        </label>
        <label>
          <span className="label">From</span>
          <input type="date" className="input" min={selected?.startDate} max={r?.to} value={r?.from ?? ""} onChange={(e) => e.target.value && setRange({ simulationId: r?.simulationId, from: e.target.value, asOf: r?.to })} />
        </label>
        <label>
          <span className="label">To</span>
          <input type="date" className="input" min={r?.from} max={selected?.endDate} value={r?.to ?? ""} onChange={(e) => e.target.value && setRange({ simulationId: r?.simulationId, from: r?.from, asOf: e.target.value })} />
        </label>
        {selected && (
          <button className="btn-ghost" onClick={() => setRange({ simulationId: selected.simulationId, from: selected.startDate, asOf: selected.endDate })}>Whole simulation</button>
        )}
      </div>

      {(report.error || pdf.error) && <div className="mb-5"><Banner>{(report.error ?? pdf.error)!.message}</Banner></div>}

      {r && (
        <>
          <div className="mb-5 flex flex-wrap items-center justify-between gap-2 text-sm text-slate-500">
            <span>
              <b className="text-slate-800">{r.houseName}</b> · {r.city} · {fmtNum(r.areaM2)} m² · {r.residentCount} residents · {words(r.heatingType)} · {r.tariffName}
            </span>
            <span>{fmtDate(r.from)} – {fmtDate(r.to)} · {r.days} days · {words(r.scenario)} scenario · generated {fmtDateTime(r.generatedAt)}</span>
          </div>

          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <KpiCard label="Total use" value={fmtKwh(r.totalKwh)} sub={`${fmtNum(r.kwhPerM2, 2)} kWh per m²`} icon={<Zap className="h-5 w-5" />} />
            <KpiCard label="Total cost" value={fmtTl(r.totalCostTl)} sub={r.tariffName} icon={<Receipt className="h-5 w-5" />} tone="amber" />
            <KpiCard label="Daily average" value={fmtKwh(r.dailyAverageKwh, 2)} sub={fmtTl(r.dailyAverageCostTl)} icon={<CalendarDays className="h-5 w-5" />} tone="sky" />
            <KpiCard label="Standby" value={fmtKwh(r.standbyKwh)} sub={r.totalKwh > 0 ? `${fmtPercent((r.standbyKwh / r.totalKwh) * 100)} of the total` : ""} icon={<Moon className="h-5 w-5" />} tone="violet" />
          </div>

          <div className="mt-5 grid gap-5 xl:grid-cols-2">
            <div className="card p-5">
              <h2 className="mb-4 font-semibold">Rooms</h2>
              <ul className="space-y-3">
                {r.rooms.map((room) => (
                  <li key={room.roomId ?? room.roomName}>
                    <div className="mb-1 flex justify-between text-sm">
                      <span>{room.roomName} <span className="text-xs text-slate-400">· {room.applianceCount} appliances</span></span>
                      <span className="tabular-nums text-slate-600">{fmtKwh(room.totalKwh)} · {fmtTl(room.costTl)} · <b className="text-slate-800">{fmtPercent(room.sharePercent)}</b></span>
                    </div>
                    <ProgressBar percent={room.sharePercent} />
                  </li>
                ))}
              </ul>
            </div>

            <div className="card overflow-hidden">
              <div className="p-5 pb-3"><h2 className="font-semibold">Months</h2></div>
              <table className="w-full text-sm">
                <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                  <tr><th className="px-5 py-2.5">Month</th><th className="px-5 py-2.5 text-right">Days</th><th className="px-5 py-2.5 text-right">Use</th><th className="px-5 py-2.5 text-right">Cost</th><th className="px-5 py-2.5 text-right">Goal</th></tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {r.months.map((m) => {
                    const over = (m.goalKwh != null && m.totalKwh > m.goalKwh) || (m.goalCostTl != null && m.costTl > m.goalCostTl);
                    return (
                      <tr key={`${m.year}-${m.month}`}>
                        <td className="px-5 py-2.5 font-medium">{monthName(m.year, m.month, "long")}</td>
                        <td className="px-5 py-2.5 text-right tabular-nums">{m.days}</td>
                        <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtKwh(m.totalKwh)}</td>
                        <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtTl(m.costTl)}</td>
                        <td className={`whitespace-nowrap px-5 py-2.5 text-right tabular-nums ${over ? "font-medium text-rose-600" : "text-slate-500"}`}>
                          {m.goalKwh == null && m.goalCostTl == null ? "–" : [m.goalKwh != null && fmtKwh(m.goalKwh), m.goalCostTl != null && fmtTl(m.goalCostTl)].filter(Boolean).join(" · ")}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card mt-5 overflow-hidden">
            <div className="p-5 pb-3"><h2 className="font-semibold">Appliances</h2></div>
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                  <tr>
                    <th className="px-5 py-2.5">Appliance</th><th className="px-5 py-2.5">Room</th><th className="px-5 py-2.5">Class</th>
                    <th className="px-5 py-2.5 text-right">Power</th><th className="px-5 py-2.5 text-right">Use</th><th className="px-5 py-2.5 text-right">Standby</th>
                    <th className="px-5 py-2.5 text-right">Cost</th><th className="px-5 py-2.5 text-right">Share</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {r.appliances.map((a) => (
                    <tr key={a.deviceId ?? a.deviceName}>
                      <td className="px-5 py-2.5 font-medium">{a.deviceName}<span className="ml-2 text-xs font-normal text-slate-400">{a.categoryName}</span></td>
                      <td className="px-5 py-2.5 text-slate-500">{a.roomName ?? "–"}</td>
                      <td className="px-5 py-2.5">{a.energyClass ?? "–"}</td>
                      <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{a.ratedPowerW != null ? `${fmtNum(a.ratedPowerW)} W` : "–"}</td>
                      <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtKwh(a.totalKwh)}</td>
                      <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtKwh(a.standbyKwh)}</td>
                      <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtTl(a.costTl)}</td>
                      <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtPercent(a.sharePercent)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          {r.recommendations.length > 0 && (
            <div className="card mt-5 p-5">
              <h2 className="mb-3 font-semibold">Recommendations</h2>
              <ul className="space-y-2">
                {r.recommendations.map((rec, i) => {
                  const info = recTypeInfo[rec.recType];
                  const Icon = info.icon;
                  return (
                    <li key={i} className="flex items-start gap-3 rounded-lg bg-slate-50 p-3 text-sm">
                      <span className={`rounded-lg p-1.5 ${info.tone}`}><Icon className="h-4 w-4" /></span>
                      <span className="flex-1">{rec.message} <span className="text-xs text-slate-400">· {rec.status.toLowerCase()}</span></span>
                      <b className="whitespace-nowrap text-brand-700">{fmtTl(rec.estSavingTl)}/mo</b>
                    </li>
                  );
                })}
              </ul>
            </div>
          )}
          <p className="mt-4 flex items-center gap-1.5 text-xs text-slate-400"><Gauge className="h-3.5 w-3.5" /> The PDF contains the same figures for the selected period.</p>
        </>
      )}
    </>
  );
}
