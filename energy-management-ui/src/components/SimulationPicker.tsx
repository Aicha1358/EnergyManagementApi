import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { simulationApi, type ConsumptionQuery } from "../api/endpoints";
import { DateInput, SimulationSelect } from "./pickers";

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
      {/* No simulation picked yet: the API uses the newest completed one, which comes first. */}
      <SimulationSelect simulations={completed} value={current?.simulationId ?? completed[0]?.simulationId} onChange={(id) => onChange({ simulationId: id })} />
      {showDate && selected && current?.asOf && (
        <DateInput min={selected.startDate} max={selected.endDate} value={current.asOf} onChange={(d) => onChange({ simulationId: selected.simulationId, asOf: d })} />
      )}
    </>
  );
}
