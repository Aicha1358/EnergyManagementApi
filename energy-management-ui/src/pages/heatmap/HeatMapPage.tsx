import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { ArrowDownRight, ArrowUpRight, Flame, Lightbulb } from "lucide-react";
import { ApiError } from "../../api/client";
import { heatMapApi, simulationApi } from "../../api/endpoints";
import { FloorPlanCanvas, type PlanRoom } from "../../components/floorplan/FloorPlanCanvas";
import { heatColor, roomIcon } from "../../components/floorplan/roomStyle";
import { NoData, NoHouse } from "../../components/NoHouse";
import { EmptyState, PageHeader, PageLoader, ProgressBar, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtKwh, fmtPercent, fmtTl, parseDateOnly, words } from "../../lib/format";

function Change({ value }: { value?: number | null }) {
  if (value == null) return <span className="text-slate-400">no previous month</span>;
  const up = value > 0;
  const Icon = up ? ArrowUpRight : ArrowDownRight;
  return (
    <span className={`inline-flex items-center gap-0.5 font-medium ${up ? "text-rose-600" : "text-brand-700"}`}>
      <Icon className="h-3.5 w-3.5" /> {fmtPercent(Math.abs(value))} vs last month
    </span>
  );
}

export function HeatMapPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const [simulationId, setSimulationId] = useState<number | undefined>();
  const [asOf, setAsOf] = useState<string | undefined>();
  const [roomId, setRoomId] = useState<number | null>(null);

  useEffect(() => { setSimulationId(undefined); setAsOf(undefined); setRoomId(null); }, [houseId]);

  const simulations = useQuery({ queryKey: ["simulations", houseId], queryFn: () => simulationApi.byHouse(houseId!), enabled: !!houseId });
  const heat = useQuery({
    queryKey: ["heatmap", houseId, simulationId, asOf],
    queryFn: () => heatMapApi.get(houseId!, { simulationId, asOf }),
    enabled: !!houseId,
    retry: false,
  });
  const query = { simulationId: heat.data?.simulationId, asOf: heat.data?.asOf };
  const room = useQuery({
    queryKey: ["heatmap-room", roomId, query.simulationId, query.asOf],
    queryFn: () => heatMapApi.room(roomId!, query),
    enabled: !!roomId && !!heat.data,
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (heat.isLoading) return <PageLoader />;
  if (heat.error instanceof ApiError && heat.error.status === 404) return <NoData houseName={house.houseName} />;
  const h = heat.data;
  if (!h) return null;

  const completed = (simulations.data ?? []).filter((s) => s.status === "Completed");
  const selected = completed.find((s) => s.simulationId === h.simulationId);
  const month = parseDateOnly(h.monthStart).toLocaleDateString("en-GB", { month: "long", year: "numeric" });

  const planRooms: PlanRoom[] = h.rooms.map((r) => {
    const Icon = roomIcon[r.roomType];
    const hot = r.intensity > 0.6;
    return {
      id: r.roomId, posX: Number(r.posX), posY: Number(r.posY), width: Number(r.width), height: Number(r.height),
      fill: heatColor(r.intensity),
      content: (
        <div className={hot ? "text-white" : "text-slate-800"}>
          <Icon className={`mx-auto h-5 w-5 ${hot ? "text-white/80" : "text-slate-500"}`} />
          <span className="mt-1 block text-xs font-semibold">{r.roomName}</span>
          <span className="block text-sm font-bold tabular-nums">{fmtKwh(r.totalKwh)}</span>
          <span className={`block text-[11px] ${hot ? "text-white/80" : "text-slate-500"}`}>{fmtPercent(r.sharePercent)}</span>
        </div>
      ),
    };
  });

  return (
    <>
      <PageHeader
        title="Heat map"
        subtitle={<>Where the electricity of {house.houseName} went in <b className="font-medium text-slate-700">{month}</b>, up to {fmtDate(h.asOf)}</>}
        actions={
          <>
            <select className="input w-auto" value={h.simulationId} onChange={(e) => { setSimulationId(Number(e.target.value)); setAsOf(undefined); }}>
              {completed.map((s) => <option key={s.simulationId} value={s.simulationId}>{fmtDate(s.startDate)} – {fmtDate(s.endDate)} · {words(s.scenario)}</option>)}
            </select>
            {selected && <input type="date" className="input w-auto" min={selected.startDate} max={selected.endDate} value={h.asOf} onChange={(e) => e.target.value && setAsOf(e.target.value)} />}
          </>
        }
      />

      {h.rooms.length === 0 ? (
        <div className="card">
          <EmptyState icon={<Flame className="h-6 w-6" />} title="No rooms on the plan" text="Draw the rooms first; the heat map colours them by consumption." action={<Link className="btn-primary" to="/floor-plan">Open the floor plan</Link>} />
        </div>
      ) : (
        <div className="grid gap-5 xl:grid-cols-[minmax(0,1fr)_380px]">
          <div className="space-y-5">
            <FloorPlanCanvas
              rooms={planRooms}
              selectedId={roomId}
              onSelect={setRoomId}
              footer={
                <div className="flex flex-wrap items-center justify-between gap-3 text-xs text-slate-500">
                  <div className="flex items-center gap-2">
                    <span>Low</span>
                    <span className="h-2.5 w-40 rounded-full" style={{ background: `linear-gradient(90deg, ${[0, 0.35, 0.7, 1].map(heatColor).join(", ")})` }} />
                    <span>High</span>
                  </div>
                  <span>
                    Total <b className="text-slate-800">{fmtKwh(h.totalKwh)}</b> · {fmtTl(h.totalCostTl)}
                    {h.unassignedKwh > 0 && <> · {fmtKwh(h.unassignedKwh)} not linked to a room</>}
                  </span>
                </div>
              }
            />
            <div className="card overflow-hidden">
              <table className="w-full text-sm">
                <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
                  <tr><th className="px-4 py-2.5">Room</th><th className="px-4 py-2.5 text-right">Use</th><th className="px-4 py-2.5 text-right">Cost</th><th className="px-4 py-2.5">Share</th><th className="px-4 py-2.5 text-right">Change</th></tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {[...h.rooms].sort((a, b) => b.totalKwh - a.totalKwh).map((r) => (
                    <tr key={r.roomId} className={`cursor-pointer hover:bg-slate-50 ${r.roomId === roomId ? "bg-brand-50/50" : ""}`} onClick={() => setRoomId(r.roomId)}>
                      <td className="px-4 py-2.5 font-medium"><span className="mr-2 inline-block h-2.5 w-2.5 rounded-sm" style={{ background: heatColor(r.intensity) }} />{r.roomName}</td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtKwh(r.totalKwh)}</td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtTl(r.costTl)}</td>
                      <td className="w-40 px-4 py-2.5"><ProgressBar percent={r.sharePercent} /></td>
                      <td className="whitespace-nowrap px-4 py-2.5 text-right text-xs">{r.changePercent == null ? <span className="text-slate-400">–</span> : <Change value={r.changePercent} />}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <aside className="card h-fit p-5">
            {!roomId ? (
              <p className="py-10 text-center text-sm text-slate-500">Click a room to see its appliances, the change from last month and saving tips.</p>
            ) : room.isLoading || !room.data ? (
              <div className="flex justify-center py-10"><Spinner /></div>
            ) : (
              <>
                <h2 className="text-lg font-semibold">{room.data.roomName}</h2>
                <p className="text-2xl font-bold tabular-nums">{fmtKwh(room.data.totalKwh)} <span className="text-base font-medium text-slate-500">· {fmtTl(room.data.costTl)}</span></p>
                <p className="mt-1 text-xs"><Change value={room.data.changePercent} /></p>

                <h3 className="mt-5 mb-2 text-sm font-semibold text-slate-700">Appliances</h3>
                {room.data.appliances.length === 0 ? (
                  <p className="text-sm text-slate-500">No appliance use in this room this month.</p>
                ) : (
                  <ul className="space-y-3">
                    {room.data.appliances.map((a) => (
                      <li key={a.deviceId ?? a.deviceName}>
                        <div className="mb-1 flex justify-between text-sm"><span>{a.deviceName}</span><span className="tabular-nums text-slate-600">{fmtKwh(a.totalKwh)} · {fmtTl(a.costTl)}</span></div>
                        <ProgressBar percent={a.sharePercent} />
                      </li>
                    ))}
                  </ul>
                )}

                {room.data.recommendations.length > 0 && (
                  <>
                    <h3 className="mt-5 mb-2 text-sm font-semibold text-slate-700">Saving tips</h3>
                    <ul className="space-y-2">
                      {room.data.recommendations.map((r) => (
                        <li key={r.recommendationId} className="flex gap-2 rounded-lg bg-amber-50 p-3 text-sm">
                          <Lightbulb className="mt-0.5 h-4 w-4 shrink-0 text-amber-600" />
                          <span>{r.message} <b className="whitespace-nowrap text-brand-700">−{fmtTl(r.estSavingTl)}/month</b></span>
                        </li>
                      ))}
                    </ul>
                  </>
                )}
              </>
            )}
          </aside>
        </div>
      )}
    </>
  );
}
