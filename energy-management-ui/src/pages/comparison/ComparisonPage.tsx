import { useQuery } from "@tanstack/react-query";
import { Bar, BarChart, CartesianGrid, Legend, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { ArrowDownRight, ArrowUpRight, CalendarRange } from "lucide-react";
import { ApiError } from "../../api/client";
import { comparisonApi } from "../../api/endpoints";
import type { Comparison } from "../../api/types";
import { axisProps, chartColors, ChartTooltip } from "../../components/charts";
import { NoData, NoHouse } from "../../components/NoHouse";
import { SimulationPicker, useConsumptionQuery } from "../../components/SimulationPicker";
import { KpiCard, PageHeader, PageLoader } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtKwh, fmtPercent, fmtTl, parseDateOnly } from "../../lib/format";

const monthLabel = (iso: string) => parseDateOnly(iso).toLocaleDateString("en-GB", { month: "long", year: "numeric" });

function Delta({ value, unit }: { value?: number | null; unit: (v: number) => string }) {
  if (value == null) return <span className="text-slate-400">–</span>;
  const up = value > 0;
  return <span className={up ? "text-rose-600" : "text-brand-700"}>{up ? "+" : "−"}{unit(Math.abs(value))}</span>;
}

export function ComparisonPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const [query, setQuery] = useConsumptionQuery(houseId);
  const comparison = useQuery({
    queryKey: ["comparison", houseId, query],
    queryFn: () => comparisonApi.get(houseId!, query),
    enabled: !!houseId,
    retry: false,
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (comparison.isLoading) return <PageLoader />;
  if (comparison.error instanceof ApiError && comparison.error.status === 404) return <NoData houseName={house.houseName} />;
  const c = comparison.data;
  if (!c) return null;

  const current = monthLabel(c.currentMonthStart);
  const previous = monthLabel(c.previousMonthStart);
  const up = (c.differencePercent ?? 0) > 0;

  return (
    <>
      <PageHeader
        title="Comparison"
        subtitle={<>{current} against {previous}, day by day, up to {fmtDate(c.asOf)}</>}
        actions={<SimulationPicker houseId={house.houseId} current={c} onChange={setQuery} />}
      />

      {!c.hasPreviousMonth && (
        <div className="mb-5 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-800">
          The simulation has no data for {previous}. Run a simulation that covers both months to compare them.
        </div>
      )}

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard label={current} value={fmtKwh(c.currentKwh)} sub={fmtTl(c.currentCostTl)} icon={<CalendarRange className="h-5 w-5" />} />
        <KpiCard label={`${previous} · same ${c.comparedDays} days`} value={fmtKwh(c.previousKwh)} sub={fmtTl(c.previousCostTl)} icon={<CalendarRange className="h-5 w-5" />} tone="sky" />
        <KpiCard
          label="Difference"
          value={c.differenceKwh == null ? "–" : `${c.differenceKwh > 0 ? "+" : "−"}${fmtKwh(Math.abs(c.differenceKwh))}`}
          sub={c.differenceTl == null ? "" : `${c.differenceTl > 0 ? "+" : "−"}${fmtTl(Math.abs(c.differenceTl))}`}
          icon={up ? <ArrowUpRight className="h-5 w-5" /> : <ArrowDownRight className="h-5 w-5" />}
          tone={up ? "rose" : "brand"}
        />
        <KpiCard
          label="Change"
          value={c.differencePercent == null ? "–" : `${up ? "+" : "−"}${fmtPercent(Math.abs(c.differencePercent))}`}
          sub={c.differencePercent == null ? "" : up ? "more than last month" : "less than last month"}
          icon={up ? <ArrowUpRight className="h-5 w-5" /> : <ArrowDownRight className="h-5 w-5" />}
          tone={up ? "rose" : "brand"}
        />
      </div>

      <div className="card mt-5 p-5">
        <h2 className="mb-4 font-semibold">Daily use · {current} vs {previous}</h2>
        <div className="h-72">
          <ResponsiveContainer>
            <BarChart data={c.days} barGap={2}>
              <CartesianGrid vertical={false} stroke={chartColors.grid} />
              <XAxis dataKey="day" {...axisProps} interval={1} />
              <YAxis {...axisProps} width={36} />
              <Tooltip
                cursor={{ fill: "#f1f5f9" }}
                content={({ active, payload }) => {
                  const p = payload?.[0]?.payload as Comparison["days"][number] | undefined;
                  return p ? (
                    <ChartTooltip active={active} label={`Day ${p.day}`} rows={[
                      { name: current, value: p.currentKwh == null ? "–" : `${fmtKwh(p.currentKwh, 2)} · ${fmtTl(p.currentCostTl)}`, color: chartColors.brand },
                      { name: previous, value: p.previousKwh == null ? "–" : `${fmtKwh(p.previousKwh, 2)} · ${fmtTl(p.previousCostTl)}`, color: chartColors.sky },
                    ]} />
                  ) : null;
                }}
              />
              <Legend iconType="circle" wrapperStyle={{ fontSize: 12 }} />
              <Bar dataKey="previousKwh" name={previous} fill={chartColors.sky} radius={[3, 3, 0, 0]} maxBarSize={14} />
              <Bar dataKey="currentKwh" name={current} fill={chartColors.brand} radius={[3, 3, 0, 0]} maxBarSize={14} />
            </BarChart>
          </ResponsiveContainer>
        </div>
      </div>

      <div className="card mt-5 overflow-hidden">
        <div className="p-5 pb-3"><h2 className="font-semibold">Appliances · change from last month</h2></div>
        <table className="w-full text-sm">
          <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
            <tr><th className="px-5 py-2.5">Appliance</th><th className="px-5 py-2.5">Room</th><th className="px-5 py-2.5 text-right">This month</th><th className="px-5 py-2.5 text-right">Cost</th><th className="px-5 py-2.5 text-right">Change</th></tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {c.appliances.map((a) => (
              <tr key={a.deviceId ?? a.deviceName}>
                <td className="px-5 py-2.5 font-medium">{a.deviceName}<span className="ml-2 text-xs font-normal text-slate-400">{a.categoryName}</span></td>
                <td className="px-5 py-2.5 text-slate-500">{a.roomName ?? "–"}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtKwh(a.totalKwh)}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtTl(a.costTl)}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums"><Delta value={a.changePercent} unit={(v) => fmtPercent(v)} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
