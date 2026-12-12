import { useEffect, useRef, useState, type MouseEvent as ReactMouseEvent, type ReactNode } from "react";
import { CalendarDays, Check, ChevronDown, ChevronLeft, ChevronRight } from "lucide-react";
import type { Simulation } from "../api/types";
import { fmtDate, parseDateOnly, toIsoDate, words } from "../lib/format";

// The browser's own date, month and select pop-ups follow the operating system language
// (Turkish month names, a list as long as the screen). These are small English replacements.

const monthsShort = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
const weekdays = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];

/** Inside a <label>, a click on blank pop-up space would otherwise re-click the trigger and close it. */
const stopLabel = (e: ReactMouseEvent) => e.preventDefault();

/** Closes a pop-up on a click outside it or on Escape. */
function usePopup() {
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (!open) return;
    const onDown = (e: MouseEvent) => { if (!ref.current?.contains(e.target as Node)) setOpen(false); };
    const onKey = (e: KeyboardEvent) => { if (e.key === "Escape") setOpen(false); };
    document.addEventListener("mousedown", onDown);
    document.addEventListener("keydown", onKey);
    return () => { document.removeEventListener("mousedown", onDown); document.removeEventListener("keydown", onKey); };
  }, [open]);
  return { open, setOpen, ref };
}

function Trigger({ children, open, disabled, onClick, icon, className = "" }: {
  children: ReactNode; open: boolean; disabled?: boolean; onClick: () => void; icon: ReactNode; className?: string;
}) {
  return (
    <button
      type="button"
      disabled={disabled}
      onClick={onClick}
      aria-expanded={open}
      className={`input flex items-center justify-between gap-2 text-left disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500 ${className}`}
    >
      <span className="truncate">{children}</span>
      {icon}
    </button>
  );
}

/** Simulation picker; the list shows five simulations and scrolls past that. */
export function SimulationSelect({ simulations, value, onChange, className = "w-auto" }: {
  simulations: Simulation[]; value?: number; onChange: (simulationId: number) => void; className?: string;
}) {
  const { open, setOpen, ref } = usePopup();
  const label = (s: Simulation) => `${fmtDate(s.startDate)} – ${fmtDate(s.endDate)} · ${words(s.scenario)}`;
  const current = simulations.find((s) => s.simulationId === value);

  return (
    <div ref={ref} className={`relative ${className}`}>
      <Trigger open={open} onClick={() => setOpen(!open)} className="w-full" icon={<ChevronDown className="h-4 w-4 shrink-0 text-slate-400" />}>
        {current ? label(current) : "Choose a simulation"}
      </Trigger>
      {open && (
        <ul role="listbox" onClick={stopLabel} className="absolute right-0 z-30 mt-1 max-h-[13.75rem] w-max min-w-full overflow-y-auto overflow-x-hidden rounded-lg border border-slate-200 bg-white py-1 shadow-lg">
          {simulations.map((s) => (
            <li key={s.simulationId}>
              <button
                type="button"
                role="option"
                aria-selected={s.simulationId === value}
                onClick={() => { onChange(s.simulationId); setOpen(false); }}
                className={`flex h-10 w-full items-center gap-2 whitespace-nowrap px-3 text-left text-sm hover:bg-slate-50 ${s.simulationId === value ? "font-medium text-brand-700" : "text-slate-700"}`}
              >
                <Check className={`h-4 w-4 shrink-0 ${s.simulationId === value ? "" : "invisible"}`} />
                {label(s)}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

/** A date ("2026-11-21") with an English calendar. */
export function DateInput({ value, onChange, min, max, className = "w-auto" }: {
  value?: string; onChange: (value: string) => void; min?: string; max?: string; className?: string;
}) {
  const { open, setOpen, ref } = usePopup();
  const start = parseDateOnly(value || min || toIsoDate(new Date()));
  const [view, setView] = useState({ year: start.getFullYear(), month: start.getMonth() });
  useEffect(() => { if (open) setView({ year: start.getFullYear(), month: start.getMonth() }); }, [open]); // eslint-disable-line react-hooks/exhaustive-deps

  const first = new Date(view.year, view.month, 1);
  const offset = (first.getDay() + 6) % 7; // Monday first
  const daysInMonth = new Date(view.year, view.month + 1, 0).getDate();
  const cells = [...Array(offset).fill(null), ...Array.from({ length: daysInMonth }, (_, i) => i + 1)];
  const iso = (day: number) => toIsoDate(new Date(view.year, view.month, day));
  const allowed = (d: string) => (!min || d >= min) && (!max || d <= max);
  const shift = (n: number) => setView(({ year, month }) => { const d = new Date(year, month + n, 1); return { year: d.getFullYear(), month: d.getMonth() }; });
  const prevAllowed = !min || toIsoDate(new Date(view.year, view.month, 0)) >= min;
  const nextAllowed = !max || toIsoDate(new Date(view.year, view.month + 1, 1)) <= max;

  return (
    <div ref={ref} className={`relative ${className}`}>
      <Trigger open={open} onClick={() => setOpen(!open)} className="w-full" icon={<CalendarDays className="h-4 w-4 shrink-0 text-slate-400" />}>
        {value ? fmtDate(value) : "Choose a date"}
      </Trigger>
      {open && (
        <div onClick={stopLabel} className="absolute right-0 z-30 mt-1 w-72 rounded-xl border border-slate-200 bg-white p-3 shadow-lg">
          <div className="mb-2 flex items-center justify-between">
            <button type="button" className="btn-ghost p-1.5 disabled:opacity-30" disabled={!prevAllowed} onClick={() => shift(-1)} aria-label="Previous month"><ChevronLeft className="h-4 w-4" /></button>
            <span className="text-sm font-semibold">{first.toLocaleDateString("en-GB", { month: "long", year: "numeric" })}</span>
            <button type="button" className="btn-ghost p-1.5 disabled:opacity-30" disabled={!nextAllowed} onClick={() => shift(1)} aria-label="Next month"><ChevronRight className="h-4 w-4" /></button>
          </div>
          <div className="grid grid-cols-7 gap-0.5 text-center text-xs">
            {weekdays.map((w) => <span key={w} className="py-1 font-medium text-slate-400">{w}</span>)}
            {cells.map((day, i) => {
              if (day == null) return <span key={`e${i}`} />;
              const d = iso(day);
              const ok = allowed(d);
              const selected = d === value;
              return (
                <button
                  key={d}
                  type="button"
                  disabled={!ok}
                  onClick={() => { onChange(d); setOpen(false); }}
                  className={`h-8 rounded-md tabular-nums ${selected ? "bg-brand-600 font-semibold text-white" : ok ? "text-slate-700 hover:bg-slate-100" : "text-slate-300"}`}
                >
                  {day}
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

/** A month ("2026-11") with English month names. */
export function MonthInput({ value, onChange, disabled, className = "w-full" }: {
  value: string; onChange: (value: string) => void; disabled?: boolean; className?: string;
}) {
  const { open, setOpen, ref } = usePopup();
  const [year, setYear] = useState(() => Number(value.slice(0, 4)) || new Date().getFullYear());
  useEffect(() => { if (open) setYear(Number(value.slice(0, 4)) || new Date().getFullYear()); }, [open, value]);
  const text = value ? new Date(Number(value.slice(0, 4)), Number(value.slice(5, 7)) - 1, 1).toLocaleDateString("en-GB", { month: "long", year: "numeric" }) : "Choose a month";

  return (
    <div ref={ref} className={`relative ${className}`}>
      <Trigger open={open} disabled={disabled} onClick={() => setOpen(!open)} className="w-full" icon={<CalendarDays className="h-4 w-4 shrink-0 text-slate-400" />}>
        {text}
      </Trigger>
      {open && (
        <div onClick={stopLabel} className="absolute left-0 z-30 mt-1 w-64 rounded-xl border border-slate-200 bg-white p-3 shadow-lg">
          <div className="mb-2 flex items-center justify-between">
            <button type="button" className="btn-ghost p-1.5" onClick={() => setYear(year - 1)} aria-label="Previous year"><ChevronLeft className="h-4 w-4" /></button>
            <span className="text-sm font-semibold tabular-nums">{year}</span>
            <button type="button" className="btn-ghost p-1.5" onClick={() => setYear(year + 1)} aria-label="Next year"><ChevronRight className="h-4 w-4" /></button>
          </div>
          <div className="grid grid-cols-3 gap-1">
            {monthsShort.map((m, i) => {
              const v = `${year}-${String(i + 1).padStart(2, "0")}`;
              return (
                <button key={m} type="button" onClick={() => { onChange(v); setOpen(false); }}
                  className={`h-9 rounded-md text-sm ${v === value ? "bg-brand-600 font-semibold text-white" : "text-slate-700 hover:bg-slate-100"}`}>
                  {m}
                </button>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}
