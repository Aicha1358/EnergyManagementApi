import { useQuery } from "@tanstack/react-query";
import { CartesianGrid, ComposedChart, Legend, Line, ResponsiveContainer, Tooltip, XAxis, YAxis, Area } from "recharts";
import { Gauge, Sigma, Thermometer, TrendingUp } from "lucide-react";
import { ApiError } from "../../api/client";
import { forecastApi } from "../../api/endpoints";
import { axisProps, chartColors, ChartTooltip } from "../../components/charts";
import { NoData, NoHouse } from "../../components/NoHouse";
import { SimulationPicker, useConsumptionQuery } from "../../components/SimulationPicker";
import { KpiCard, PageHeader, PageLoader } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtDay, fmtKwh, fmtNum, fmtPercent, fmtTl, parseDateOnly } from "../../lib/format";

interface Point {
  date: string;
  actual?: number;
  tracked?: number;
  predicted?: number;
  temperature?: number;
  cost?: number;
  source?: string;
}

const sourceText: Record<string, string> = { Observed: "observed", Forecast: "weather forecast", Seasonal: "seasonal average" };

export function ForecastPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const [query, setQuery] = useConsumptionQuery(houseId);
  const forecast = useQuery({
    queryKey: ["forecast", houseId, query],
    queryFn: () => forecastApi.get(houseId!, query),
    enabled: !!houseId,
    retry: false,
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (forecast.isLoading) return <PageLoader />;
  if (forecast.error instanceof ApiError && forecast.error.status === 404) return <NoData houseName={house.houseName} />;
  const f = forecast.data;
  if (!f) return null;

  // Past days: what the model would have predicted vs what happened; then the days ahead.
  const points: Point[] = [
    ...f.tracked.map((t) => ({ date: t.date, actual: t.actualKwh, tracked: t.predictedKwh })),
    ...f.days.map((d) => ({ date: d.date, predicted: d.predictedKwh, temperature: d.temperatureC, cost: d.predictedCostTl, source: d.temperatureSource })),
  ];
  // Join the two lines at "today".
  const lastTracked = points[f.tracked.length - 1];
  if (lastTracked && f.days.length) lastTracked.predicted = lastTracked.actual;

  const weekKwh = f.days.slice(0, 7).reduce((s, d) => s + d.predictedKwh, 0);
  const weekTl = f.days.slice(0, 7).reduce((s, d) => s + d.predictedCostTl, 0);
  const regression = f.method === "LinearRegression";

  return (
    <>
      <PageHeader
        title="Forecast"
        subtitle={<>Expected daily use of {house.houseName} after {fmtDate(f.asOf)}, from its own history and the temperature</>}
        actions={<SimulationPicker houseId={house.houseId} current={f} onChange={setQuery} />}
      />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard label="Next 7 days" value={fmtKwh(weekKwh)} sub={fmtTl(weekTl)} icon={<TrendingUp className="h-5 w-5" />} />
        <KpiCard label="Expected daily average" value={fmtKwh(f.days.length ? f.days.reduce((s, d) => s + d.predictedKwh, 0) / f.days.length : 0, 2)} sub={`over ${f.days.length} days · ${fmtTl(f.days.length ? f.days.reduce((s, d) => s + d.predictedCostTl, 0) / f.days.length : 0)} a day`} icon={<Sigma className="h-5 w-5" />} tone="sky" />
        <KpiCard
          label="Model"
          value={regression ? "Temperature regression" : "Moving average"}
          sub={regression && f.slope != null ? `${f.slope >= 0 ? "+" : ""}${fmtNum(f.slope, 3)} kWh per °C · ${f.trainingDays} days` : `${f.trainingDays} days of history`}
          icon={<Thermometer className="h-5 w-5" />}
          tone="violet"
        />
        <KpiCard
          label="Accuracy (MAPE)"
          value={f.trackedMapePercent != null ? fmtPercent(f.trackedMapePercent) : f.mapePercent != null ? fmtPercent(f.mapePercent) : "–"}
          sub={f.trackedMapePercent != null ? `average error over the last ${f.tracked.length} days` : `fit error over ${f.mapeDays} days`}
          icon={<Gauge className="h-5 w-5" />}
          tone="amber"
        />
      </div>

      <div className="card mt-5 p-5">
        <div className="mb-4 flex flex-wrap items-baseline justify-between gap-2">
          <h2 className="font-semibold">Actual and expected use</h2>
          <span className="text-xs text-slate-400">kWh per day · temperature on the right axis{f.tracked.length === 0 && " · earlier forecasts are compared with what happened once their days have passed"}</span>
        </div>
        <div className="h-80">
          <ResponsiveContainer>
            <ComposedChart data={points}>
              <defs>
                <linearGradient id="fcArea" x1="0" y1="0" x2="0" y2="1">
                  <stop offset="0%" stopColor={chartColors.brand} stopOpacity={0.25} />
                  <stop offset="100%" stopColor={chartColors.brand} stopOpacity={0} />
                </linearGradient>
              </defs>
              <CartesianGrid vertical={false} stroke={chartColors.grid} />
              <XAxis dataKey="date" {...axisProps} tickFormatter={(v: string) => fmtDay(v)} minTickGap={24} />
              <YAxis yAxisId="kwh" {...axisProps} width={36} />
              <YAxis yAxisId="temp" orientation="right" {...axisProps} width={36} unit="°" />
              <Tooltip
                content={({ active, payload }) => {
                  const p = payload?.[0]?.payload as Point | undefined;
                  if (!p) return null;
                  const rows = [
                    p.actual != null && { name: "Actual", value: fmtKwh(p.actual, 2), color: chartColors.brandDark },
                    p.tracked != null && { name: "Model said", value: fmtKwh(p.tracked, 2), color: chartColors.axis },
                    p.cost != null && { name: "Expected", value: `${fmtKwh(p.predicted, 2)} · ${fmtTl(p.cost)}`, color: chartColors.brand },
                    p.temperature != null && { name: "Temperature", value: `${fmtNum(p.temperature, 1)} °C (${sourceText[p.source ?? ""] ?? p.source})`, color: chartColors.amber },
                  ].filter(Boolean) as { name: string; value: string; color: string }[];
                  return <ChartTooltip active={active} label={parseDateOnly(p.date).toLocaleDateString("en-GB", { weekday: "short", day: "2-digit", month: "short" })} rows={rows} />;
                }}
              />
              <Legend iconType="circle" wrapperStyle={{ fontSize: 12 }} />
              {f.tracked.length > 0 && <Line yAxisId="kwh" dataKey="actual" name="Actual" stroke={chartColors.brandDark} strokeWidth={2} dot={false} />}
              {f.tracked.length > 0 && <Line yAxisId="kwh" dataKey="tracked" name="Model said" stroke={chartColors.axis} strokeDasharray="4 4" strokeWidth={1.5} dot={false} />}
              <Area yAxisId="kwh" dataKey="predicted" name="Expected" stroke={chartColors.brand} strokeWidth={2} strokeDasharray="6 3" fill="url(#fcArea)" connectNulls={false} />
              <Line yAxisId="temp" dataKey="temperature" name="Temperature" stroke={chartColors.amber} strokeWidth={1.5} dot={false} />
            </ComposedChart>
          </ResponsiveContainer>
        </div>
      </div>

      <div className="card mt-5 overflow-hidden">
        <div className="p-5 pb-3"><h2 className="font-semibold">Day by day</h2></div>
        <table className="w-full text-sm">
          <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
            <tr><th className="px-5 py-2.5">Day</th><th className="px-5 py-2.5 text-right">Temperature</th><th className="px-5 py-2.5">Source</th><th className="px-5 py-2.5 text-right">Expected use</th><th className="px-5 py-2.5 text-right">Cost</th></tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {f.days.map((d) => (
              <tr key={d.date}>
                <td className="px-5 py-2.5 font-medium">{parseDateOnly(d.date).toLocaleDateString("en-GB", { weekday: "short", day: "2-digit", month: "short" })}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtNum(d.temperatureC, 1)} °C</td>
                <td className="px-5 py-2.5 text-slate-500">{sourceText[d.temperatureSource] ?? d.temperatureSource}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtKwh(d.predictedKwh, 2)}</td>
                <td className="whitespace-nowrap px-5 py-2.5 text-right tabular-nums">{fmtTl(d.predictedCostTl)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
