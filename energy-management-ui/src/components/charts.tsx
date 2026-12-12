import type { ReactNode } from "react";

export const chartColors = {
  brand: "#10b981",
  brandDark: "#047857",
  sky: "#0ea5e9",
  amber: "#f59e0b",
  grid: "#e2e8f0",
  axis: "#94a3b8",
};

export const axisProps = {
  tick: { fill: chartColors.axis, fontSize: 12 },
  tickLine: false,
  axisLine: false,
} as const;

/** Tooltip body in the app's card style. */
export function ChartTooltip({ active, label, rows }: { active?: boolean; label?: ReactNode; rows: { name: string; value: string; color: string }[] }) {
  if (!active) return null;
  return (
    <div className="rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs shadow-lg">
      <div className="mb-1 font-medium text-slate-900">{label}</div>
      {rows.map((r) => (
        <div key={r.name} className="flex items-center gap-2 text-slate-600">
          <span className="h-2 w-2 rounded-full" style={{ background: r.color }} />
          {r.name}: <span className="font-medium text-slate-900">{r.value}</span>
        </div>
      ))}
    </div>
  );
}
