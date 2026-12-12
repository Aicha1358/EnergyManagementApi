import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { Check, Clock, Lightbulb, MoonStar, PiggyBank, Plug, RefreshCw, Replace, RotateCcw, Sparkles, X, type LucideIcon } from "lucide-react";
import { recommendationApi } from "../../api/endpoints";
import type { RecommendationStatus, RecommendationType } from "../../api/types";
import { NoHouse } from "../../components/NoHouse";
import { SimulationPicker, useConsumptionQuery } from "../../components/SimulationPicker";
import { Banner, EmptyState, KpiCard, PageHeader, PageLoader, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDateTime, fmtKwh, fmtTl } from "../../lib/format";

export const recTypeInfo: Record<RecommendationType, { label: string; icon: LucideIcon; tone: string }> = {
  TimeShifting: { label: "Run at cheaper hours", icon: MoonStar, tone: "bg-indigo-50 text-indigo-600" },
  TariffChange: { label: "Change tariff", icon: RefreshCw, tone: "bg-sky-50 text-sky-600" },
  Standby: { label: "Cut standby power", icon: Plug, tone: "bg-amber-50 text-amber-600" },
  ApplianceReplacement: { label: "Replace appliance", icon: Replace, tone: "bg-emerald-50 text-emerald-600" },
};

const statusBadge: Record<RecommendationStatus, string> = {
  Pending: "bg-slate-100 text-slate-600",
  Applied: "bg-brand-100 text-brand-800",
  Rejected: "bg-rose-50 text-rose-700",
};

const filters: (RecommendationStatus | "All")[] = ["All", "Pending", "Applied", "Rejected"];

export function RecommendationsPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const qc = useQueryClient();
  const [filter, setFilter] = useState<RecommendationStatus | "All">("All");
  const [query, setQuery] = useConsumptionQuery(houseId);
  const [generated, setGenerated] = useState<string | null>(null);

  const list = useQuery({
    queryKey: ["recommendations", houseId],
    queryFn: () => recommendationApi.byHouse(houseId!),
    enabled: !!houseId,
  });
  const refresh = () => {
    qc.invalidateQueries({ queryKey: ["recommendations", houseId] });
    qc.invalidateQueries({ queryKey: ["heatmap-room"] });
  };
  const generate = useMutation({
    mutationFn: () => recommendationApi.generate(houseId!, query),
    onSuccess: (r) => {
      setGenerated(`${r.items.filter((i) => i.status === "Pending").length} suggestions ready, worth up to ${fmtTl(r.pendingSavingTl)} a month.`);
      refresh();
    },
  });
  const setStatus = useMutation({
    mutationFn: ({ id, status }: { id: number; status: RecommendationStatus }) => recommendationApi.setStatus(id, status),
    onSuccess: refresh,
  });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (list.isLoading) return <PageLoader />;
  const data = list.data;
  const items = (data?.items ?? []).filter((i) => filter === "All" || i.status === filter);
  const count = (s: RecommendationStatus | "All") => (data?.items ?? []).filter((i) => s === "All" || i.status === s).length;

  return (
    <>
      <PageHeader
        title="Recommendations"
        subtitle={<>Saving suggestions for {house.houseName}, worked out from its usage profile, its tariff and the appliance catalogue</>}
        actions={
          <>
            <SimulationPicker houseId={house.houseId} current={query.simulationId ? { simulationId: query.simulationId } : undefined} onChange={setQuery} showDate={false} />
            <button className="btn-primary" onClick={() => generate.mutate()} disabled={generate.isPending}>
              {generate.isPending ? <Spinner className="h-4 w-4 text-white" /> : <Sparkles className="h-4 w-4" />} Analyse again
            </button>
          </>
        }
      />

      {generate.error && <div className="mb-4"><Banner>{generate.error.message}</Banner></div>}
      {generated && <div className="mb-4"><Banner kind="success">{generated}</Banner></div>}

      <div className="grid gap-4 sm:grid-cols-3">
        <KpiCard label="Possible saving" value={`${fmtTl(data?.pendingSavingTl)} / month`} sub={`${fmtKwh(data?.pendingSavingKwh)} from pending suggestions`} icon={<Lightbulb className="h-5 w-5" />} tone="amber" />
        <KpiCard label="Applied" value={`${fmtTl(data?.appliedSavingTl)} / month`} sub={`${fmtKwh(data?.appliedSavingKwh)} saved with what you applied`} icon={<PiggyBank className="h-5 w-5" />} />
        <KpiCard label="Suggestions" value={count("All")} sub={`${count("Pending")} pending · ${count("Applied")} applied · ${count("Rejected")} rejected`} icon={<Clock className="h-5 w-5" />} tone="sky" />
      </div>

      <div className="mt-6 mb-4 flex flex-wrap items-center justify-between gap-3">
        <div className="flex gap-1 rounded-xl bg-slate-100 p-1">
          {filters.map((f) => (
            <button key={f} onClick={() => setFilter(f)} className={`rounded-lg px-3 py-1.5 text-sm font-medium ${filter === f ? "bg-white text-slate-900 shadow-sm" : "text-slate-500 hover:text-slate-700"}`}>
              {f} <span className="text-xs text-slate-400">{count(f)}</span>
            </button>
          ))}
        </div>
        <Link to="/what-if" className="text-sm font-medium text-brand-700 hover:underline">Try changes together in What if? →</Link>
      </div>

      {items.length === 0 ? (
        <div className="card">
          <EmptyState
            icon={<Lightbulb className="h-6 w-6" />}
            title={count("All") === 0 ? "No suggestions yet" : `No ${filter.toLowerCase()} suggestions`}
            text={count("All") === 0 ? "Analyse the house to get suggestions. It needs a completed simulation." : undefined}
            action={count("All") === 0 ? <button className="btn-primary" onClick={() => generate.mutate()} disabled={generate.isPending}><Sparkles className="h-4 w-4" /> Analyse now</button> : undefined}
          />
        </div>
      ) : (
        <ul className="grid gap-4 lg:grid-cols-2">
          {items.map((r) => {
            const info = recTypeInfo[r.recType];
            const Icon = info.icon;
            const busy = setStatus.isPending && setStatus.variables?.id === r.recommendationId;
            return (
              <li key={r.recommendationId} className={`card flex flex-col p-5 ${r.status === "Rejected" ? "opacity-70" : ""}`}>
                <div className="flex items-start gap-3">
                  <span className={`rounded-xl p-2.5 ${info.tone}`}><Icon className="h-5 w-5" /></span>
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-sm font-semibold">{info.label}</span>
                      {r.deviceName && <span className="text-sm text-slate-500">· {r.deviceName}</span>}
                      <span className={`badge ml-auto ${statusBadge[r.status]}`}>{r.status}</span>
                    </div>
                    <p className="mt-1.5 text-sm text-slate-600">{r.message}</p>
                  </div>
                </div>
                <div className="mt-4 flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 pt-4">
                  <div>
                    <span className="text-lg font-bold text-brand-700">{fmtTl(r.estSavingTl)}</span>
                    <span className="text-sm text-slate-500"> / month · {fmtKwh(r.estSavingKwh)}</span>
                    <p className="text-xs text-slate-400">{fmtDateTime(r.createdAt)}</p>
                  </div>
                  <div className="flex gap-2">
                    {busy ? <Spinner className="h-5 w-5" /> : r.status === "Pending" ? (
                      <>
                        <button className="btn-ghost h-9 text-rose-600" onClick={() => setStatus.mutate({ id: r.recommendationId, status: "Rejected" })}><X className="h-4 w-4" /> Reject</button>
                        <button className="btn-primary h-9" onClick={() => setStatus.mutate({ id: r.recommendationId, status: "Applied" })}><Check className="h-4 w-4" /> I applied it</button>
                      </>
                    ) : (
                      <button className="btn-ghost h-9" onClick={() => setStatus.mutate({ id: r.recommendationId, status: "Pending" })}><RotateCcw className="h-4 w-4" /> Back to pending</button>
                    )}
                  </div>
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </>
  );
}
