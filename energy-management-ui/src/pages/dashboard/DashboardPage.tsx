import { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Area, AreaChart, Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { CalendarDays, CalendarRange, Moon, Receipt, Sun, Target } from "lucide-react";
import { ApiError } from "../../api/client";
import { dashboardApi, simulationApi } from "../../api/endpoints";
import type { Dashboard } from "../../api/types";
import { axisProps, chartColors, ChartTooltip } from "../../components/charts";
import { NoData, NoHouse } from "../../components/NoHouse";
import { Banner, KpiCard, PageHeader, PageLoader, ProgressBar } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtDay, fmtKwh, fmtNum, fmtPercent, fmtTl, monthName, words } from "../../lib/format";

export function DashboardPage() {
  const { house, loading: housesLoading } = useHouse();
  const [simulationId, setSimulationId] = useState<number | undefined>();
  const [asOf, setAsOf] = useState<string | undefined>();
  const houseId = house?.houseId;

  const simulations = useQuery({
    queryKey: ["simulations", houseId],
    queryFn: () => simulationApi.byHouse(houseId!),
    enabled: !!houseId,
  });
  const dashboard = useQuery({
    queryKey: ["dashboard", houseId, simulationId, asOf],
    queryFn: () => dashboardApi.get(houseId!, { simulationId, asOf }),
    enabled: !!houseId,
    retry: false,
  });

  if (housesLoading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (dashboard.isLoading) return <PageLoader />;
  if (dashboard.error instanceof ApiError && dashboard.error.status === 404) return <NoData houseName={house.houseName} />;

  const completed = (simulations.data ?? []).filter((s) => s.status === "Completed");
  const selected = completed.find((s) => s.simulationId === (simulationId ?? dashboard.data?.simulationId));
  const d = dashboard.data;

  return (
    <>
      <PageHeader
        title="Dashboard"
        subtitle={d && <>As of <b className="font-medium text-slate-700">{fmtDate(d.asOf)}</b> · {words(d.scenario)} scenario</>}
        actions={
          <>
            <select className="input w-auto" value={simulationId ?? d?.simulationId ?? ""} onChange={(e) => { setSimulationId(Number(e.target.value)); setAsOf(undefined); }}>
              {completed.map((s) => (
                <option key={s.simulationId} value={s.simulationId}>
                  {fmtDate(s.startDate)} – {fmtDate(s.endDate)} · {words(s.scenario)}
                </option>
              ))}
            </select>
            {selected && (
              <input
                type="date"
                className="input w-auto"
                min={selected.startDate}
                max={selected.endDate}
                value={asOf ?? d?.asOf ?? ""}
                onChange={(e) => setAsOf(e.target.value || undefined)}
              />
            )}
          </>
        }
      />
      {dashboard.error && <Banner>{(dashboard.error as Error).message}</Banner>}
      {d && <DashboardBody d={d} />}
    </>
  );
}

function DashboardBody({ d }: { d: Dashboard }) {
  const monthLabel = monthName(Number(d.monthStart.slice(0, 4)), Number(d.monthStart.slice(5, 7)), "long");
  return (
    <div className="space-y-6">
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard label="Today" value={fmtKwh(d.todayKwh, 2)} sub={fmtTl(d.todayCostTl)} icon={<Sun className="h-5 w-5" />} />
        <KpiCard label="Last 7 days" value={fmtKwh(d.weekKwh)} sub={fmtTl(d.weekCostTl)} icon={<CalendarDays className="h-5 w-5" />} tone="sky" />
        <KpiCard label={monthLabel} value={fmtKwh(d.monthKwh)} sub={fmtTl(d.monthCostTl)} icon={<CalendarRange className="h-5 w-5" />} tone="violet" />
        <KpiCard
          label={d.isBillEstimated ? "Estimated bill" : "Month's bill"}
          value={fmtTl(d.estimatedBillTl)}
          sub={d.isBillEstimated ? "projected to the end of the month" : "complete month"}
          icon={<Receipt className="h-5 w-5" />}
          tone="amber"
        />
      </div>

      <div className="grid gap-6 xl:grid-cols-3">
        <div className="card p-5 xl:col-span-2">
          <div className="mb-4 flex items-center justify-between">
            <h2 className="font-semibold text-slate-900">Daily consumption · {monthLabel}</h2>
            <span className="text-xs text-slate-500">kWh per day</span>
          </div>
          <div className="h-72">
            <ResponsiveContainer>
              <AreaChart data={d.monthDays} margin={{ left: -16, right: 8, top: 4 }}>
                <defs>
                  <linearGradient id="kwhFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor={chartColors.brand} stopOpacity={0.35} />
                    <stop offset="100%" stopColor={chartColors.brand} stopOpacity={0} />
                  </linearGradient>
                </defs>
                <CartesianGrid vertical={false} stroke={chartColors.grid} />
                <XAxis dataKey="date" tickFormatter={(v) => String(Number(v.slice(8, 10)))} {...axisProps} />
                <YAxis {...axisProps} />
                <Tooltip
                  content={({ active, payload }) => {
                    const p = payload?.[0]?.payload as Dashboard["monthDays"][number] | undefined;
                    return p ? (
                      <ChartTooltip active={active} label={fmtDate(p.date)} rows={[
                        { name: "Use", value: fmtKwh(p.totalKwh, 2), color: chartColors.brand },
                        { name: "Cost", value: fmtTl(p.totalCostTl), color: chartColors.amber },
                      ]} />
                    ) : null;
                  }}
                />
                <Area type="monotone" dataKey="totalKwh" stroke={chartColors.brand} strokeWidth={2} fill="url(#kwhFill)" />
              </AreaChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="space-y-6">
          <GoalCard d={d} />
          <div className="card p-5">
            <div className="flex items-center gap-2">
              <Moon className="h-4.5 w-4.5 text-violet-500" />
              <h2 className="font-semibold text-slate-900">Standby consumption</h2>
            </div>
            <p className="mt-3 text-2xl font-semibold text-slate-900">{fmtKwh(d.monthStandbyKwh)}</p>
            <p className="mt-1 text-sm text-slate-500">{fmtPercent(d.standbySharePercent)} of this month's use went to appliances that were only plugged in.</p>
            <div className="mt-3"><ProgressBar percent={d.standbySharePercent * 5} tone="amber" /></div>
          </div>
        </div>
      </div>

      <div className="grid gap-6 xl:grid-cols-3">
        <div className="card p-5">
          <h2 className="mb-4 font-semibold text-slate-900">Last 7 days</h2>
          <div className="h-60">
            <ResponsiveContainer>
              <BarChart data={d.week} margin={{ left: -16, right: 8 }}>
                <CartesianGrid vertical={false} stroke={chartColors.grid} />
                <XAxis dataKey="date" tickFormatter={(v) => fmtDay(v)} {...axisProps} />
                <YAxis {...axisProps} />
                <Tooltip
                  cursor={{ fill: "#f1f5f9" }}
                  content={({ active, payload }) => {
                    const p = payload?.[0]?.payload as Dashboard["week"][number] | undefined;
                    return p ? <ChartTooltip active={active} label={fmtDate(p.date)} rows={[
                      { name: "Use", value: fmtKwh(p.totalKwh, 2), color: chartColors.sky },
                      { name: "Cost", value: fmtTl(p.totalCostTl), color: chartColors.amber },
                    ]} /> : null;
                  }}
                />
                <Bar dataKey="totalKwh" fill={chartColors.sky} radius={[6, 6, 0, 0]} maxBarSize={40} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card p-5 xl:col-span-2">
          <h2 className="mb-4 font-semibold text-slate-900">Top appliances this month</h2>
          {d.topAppliances.length === 0 ? (
            <p className="text-sm text-slate-500">No appliance used energy in this period.</p>
          ) : (
            <ul className="space-y-3.5">
              {d.topAppliances.map((a) => (
                <li key={a.deviceId ?? "unidentified"}>
                  <div className="flex items-baseline justify-between gap-3 text-sm">
                    <span className="min-w-0 truncate">
                      <span className="font-medium text-slate-800">{a.deviceName}</span>
                      <span className="text-slate-400"> · {a.roomName ?? a.categoryName ?? "unknown outlet"}</span>
                    </span>
                    <span className="shrink-0 tabular-nums text-slate-600">
                      {fmtKwh(a.totalKwh)} · {fmtTl(a.costTl)}
                      {a.changePercent != null && (
                        <span className={`ml-2 text-xs ${a.changePercent > 0 ? "text-rose-600" : "text-emerald-600"}`}>
                          {a.changePercent > 0 ? "▲" : "▼"} {fmtPercent(Math.abs(a.changePercent), 0)}
                        </span>
                      )}
                    </span>
                  </div>
                  <div className="mt-1.5 flex items-center gap-3">
                    <div className="flex-1"><ProgressBar percent={a.sharePercent} tone="brand" /></div>
                    <span className="w-12 text-right text-xs tabular-nums text-slate-500">{fmtPercent(a.sharePercent, 0)}</span>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </div>

      {d.months.length > 1 && (
        <div className="card p-5">
          <h2 className="mb-4 font-semibold text-slate-900">Monthly history</h2>
          <div className="h-64">
            <ResponsiveContainer>
              <BarChart data={d.months.map((m) => ({ ...m, label: monthName(m.year, m.month) }))} margin={{ left: -16, right: 8 }}>
                <CartesianGrid vertical={false} stroke={chartColors.grid} />
                <XAxis dataKey="label" {...axisProps} />
                <YAxis {...axisProps} />
                <Tooltip
                  cursor={{ fill: "#f1f5f9" }}
                  content={({ active, payload }) => {
                    const p = payload?.[0]?.payload as (Dashboard["months"][number] & { label: string }) | undefined;
                    return p ? <ChartTooltip active={active} label={`${monthName(p.year, p.month, "long")} (${p.daysCovered} days)`} rows={[
                      { name: "Use", value: fmtKwh(p.totalKwh), color: chartColors.brandDark },
                      { name: "Cost", value: fmtTl(p.totalCostTl), color: chartColors.amber },
                    ]} /> : null;
                  }}
                />
                <Bar dataKey="totalKwh" fill={chartColors.brandDark} radius={[6, 6, 0, 0]} maxBarSize={56} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>
      )}
    </div>
  );
}

function GoalCard({ d }: { d: Dashboard }) {
  const goal = d.goal;
  return (
    <div className="card p-5">
      <div className="flex items-center gap-2">
        <Target className="h-4.5 w-4.5 text-brand-600" />
        <h2 className="font-semibold text-slate-900">Monthly goal</h2>
      </div>
      {!goal ? (
        <p className="mt-3 text-sm text-slate-500">No goal for this month. Set one under Goals & alerts to get a warning at 80%.</p>
      ) : (
        <div className="mt-4 space-y-4">
          {goal.targetKwh != null && goal.kwhUsedPercent != null && (
            <GoalLine label={`${fmtNum(goal.targetKwh)} kWh`} used={goal.kwhUsedPercent} projected={goal.kwhProjectedPercent} />
          )}
          {goal.targetCostTl != null && goal.costUsedPercent != null && (
            <GoalLine label={fmtTl(goal.targetCostTl, 0)} used={goal.costUsedPercent} projected={goal.costProjectedPercent} />
          )}
        </div>
      )}
    </div>
  );
}

function GoalLine({ label, used, projected }: { label: string; used: number; projected?: number | null }) {
  return (
    <div>
      <div className="mb-1.5 flex justify-between text-sm">
        <span className="text-slate-600">Goal {label}</span>
        <span className="font-medium tabular-nums text-slate-900">{fmtPercent(used, 0)}</span>
      </div>
      <ProgressBar percent={used} />
      {projected != null && (
        <p className={`mt-1.5 text-xs ${projected > 100 ? "text-rose-600" : "text-slate-500"}`}>
          On track for {fmtPercent(projected, 0)} by the end of the month.
        </p>
      )}
    </div>
  );
}
