import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { simulationApi, type ConsumptionQuery } from "../api/endpoints";
import { fmtDate, words } from "../lib/format";

/** Selected simulation and "as of" date, reset when the house changes. */
export function useConsumptionQuery(houseId?: number) {
  const [query, setQuery] = useState<ConsumptionQuery>({});
  useEffect(() => setQuery({}), [houseId]);
  return [query, setQuery] as const;
}

/**
 * Simulation selector plus an optional "as of" date, for pages built on one simulation.
 * `current` is what the API actually used (its defaults), so the controls always show real values.
 */
export function SimulationPicker({ houseId, current, onChange, showDate = true }: {
  houseId: number;
  current?: { simulationId: number; asOf?: string };
  onChange: (q: ConsumptionQuery) => void;
  showDate?: boolean;
}) {
  const simulations = useQuery({ queryKey: ["simulations", houseId], queryFn: () => simulationApi.byHouse(houseId) });
  const completed = (simulations.data ?? []).filter((s) => s.status === "Completed");
  const selected = completed.find((s) => s.simulationId === current?.simulationId);

  return (
    <>
      <select className="input w-auto" value={current?.simulationId ?? ""} onChange={(e) => onChange({ simulationId: Number(e.target.value) })}>
        {completed.map((s) => (
          <option key={s.simulationId} value={s.simulationId}>{fmtDate(s.startDate)} – {fmtDate(s.endDate)} · {words(s.scenario)}</option>
        ))}
      </select>
      {showDate && selected && current?.asOf && (
        <input
          type="date"
          className="input w-auto"
          min={selected.startDate}
          max={selected.endDate}
          value={current.asOf}
          onChange={(e) => e.target.value && onChange({ simulationId: selected.simulationId, asOf: e.target.value })}
        />
      )}
    </>
  );
}
