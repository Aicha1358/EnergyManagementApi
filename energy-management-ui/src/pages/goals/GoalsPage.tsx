import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { AlertTriangle, BellRing, CheckCheck, Gauge, HelpCircle, Mail, Pencil, Radar, Target, Trash2, TrendingUp, type LucideIcon } from "lucide-react";
import { alertApi, alertCheckApi, dashboardApi, goalApi } from "../../api/endpoints";
import type { AlertType, Goal, SaveGoalRequest } from "../../api/types";
import { NoHouse } from "../../components/NoHouse";
import { Banner, ConfirmButton, EmptyState, Field, PageHeader, PageLoader, ProgressBar, Spinner } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtDateTime, fmtKwh, fmtPercent, fmtTl, parseDateOnly } from "../../lib/format";

const alertInfo: Record<AlertType, { label: string; icon: LucideIcon; tone: string }> = {
  GoalReached80: { label: "80% of goal", icon: Gauge, tone: "bg-amber-50 text-amber-600" },
  GoalExceeded: { label: "Goal exceeded", icon: AlertTriangle, tone: "bg-rose-50 text-rose-600" },
  AbnormalConsumption: { label: "Unusual day", icon: TrendingUp, tone: "bg-violet-50 text-violet-600" },
  UnidentifiedLoad: { label: "Unknown load", icon: HelpCircle, tone: "bg-sky-50 text-sky-600" },
};

const monthText = (iso: string) => parseDateOnly(iso).toLocaleDateString("en-GB", { month: "long", year: "numeric" });

export function GoalsPage() {
  const { house, loading } = useHouse();
  const houseId = house?.houseId;
  const qc = useQueryClient();
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [editing, setEditing] = useState<Goal | null>(null);
  const [checked, setChecked] = useState<string | null>(null);

  const dashboard = useQuery({ queryKey: ["dashboard", houseId, undefined, undefined], queryFn: () => dashboardApi.get(houseId!), enabled: !!houseId, retry: false });
  const goals = useQuery({ queryKey: ["goals", houseId], queryFn: () => goalApi.byHouse(houseId!), enabled: !!houseId });
  const alerts = useQuery({ queryKey: ["alerts", houseId, unreadOnly], queryFn: () => alertApi.byHouse(houseId!, unreadOnly), enabled: !!houseId });

  const refreshAlerts = () => qc.invalidateQueries({ queryKey: ["alerts", houseId] });
  const saveGoal = useMutation({
    mutationFn: (body: SaveGoalRequest) => goalApi.save(houseId!, body),
    onSuccess: () => {
      setEditing(null);
      qc.invalidateQueries({ queryKey: ["goals", houseId] });
      qc.invalidateQueries({ queryKey: ["dashboard", houseId] });
      refreshAlerts();
    },
  });
  const removeGoal = useMutation({
    mutationFn: (id: number) => goalApi.remove(id),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ["goals", houseId] }); qc.invalidateQueries({ queryKey: ["dashboard", houseId] }); },
  });
  const check = useMutation({
    mutationFn: () => alertCheckApi.check(houseId!),
    onSuccess: (created) => {
      const n = Array.isArray(created) ? created.length : 0;
      setChecked(n === 0 ? "Checked the last 30 days: nothing new." : `Checked the last 30 days: ${n} new alert${n > 1 ? "s" : ""}.`);
      refreshAlerts();
    },
  });
  const markRead = useMutation({ mutationFn: (id: number) => alertApi.markRead(id), onSuccess: refreshAlerts });
  const markAll = useMutation({ mutationFn: () => alertApi.markAllRead(houseId!), onSuccess: refreshAlerts });
  const removeAlert = useMutation({ mutationFn: (id: number) => alertApi.remove(id), onSuccess: refreshAlerts });

  if (loading) return <PageLoader />;
  if (!house) return <NoHouse />;
  if (goals.isLoading) return <PageLoader />;

  const d = dashboard.data;
  const progress = d?.goal;
  const goalList = [...(goals.data ?? [])].sort((a, b) => b.goalMonth.localeCompare(a.goalMonth));
  const defaultMonth = d ? d.asOf.slice(0, 7) + "-01" : new Date().toISOString().slice(0, 7) + "-01";

  return (
    <>
      <PageHeader title="Goals & alerts" subtitle={<>Monthly limits for {house.houseName} and the warnings they trigger</>} />

      <div className="grid gap-5 xl:grid-cols-[420px_minmax(0,1fr)]">
        <div className="space-y-5">
          {progress && d && (
            <div className="card p-5">
              <div className="mb-3 flex items-center gap-2">
                <Target className="h-5 w-5 text-brand-600" />
                <h2 className="font-semibold">{monthText(d.monthStart)}</h2>
                <span className="ml-auto text-xs text-slate-400">as of {parseDateOnly(d.asOf).toLocaleDateString("en-GB", { day: "2-digit", month: "short" })}</span>
              </div>
              {[
                progress.targetKwh != null && { label: `${fmtKwh(d.monthKwh)} of ${fmtKwh(progress.targetKwh)}`, used: progress.kwhUsedPercent, projected: progress.kwhProjectedPercent },
                progress.targetCostTl != null && { label: `${fmtTl(d.monthCostTl)} of ${fmtTl(progress.targetCostTl)}`, used: progress.costUsedPercent, projected: progress.costProjectedPercent },
              ].filter(Boolean).map((row) => {
                const r = row as { label: string; used?: number | null; projected?: number | null };
                const used = r.used ?? 0;
                return (
                  <div key={r.label} className="mb-3 last:mb-0">
                    <div className="mb-1 flex justify-between text-sm"><span>{r.label}</span><b className="tabular-nums">{fmtPercent(used)}</b></div>
                    <ProgressBar percent={used} tone={used >= 100 ? "rose" : used >= 80 ? "amber" : "brand"} />
                    {r.projected != null && <p className={`mt-1 text-xs ${r.projected > 100 ? "text-rose-600" : "text-slate-500"}`}>At this pace the month ends at {fmtPercent(r.projected)}.</p>}
                  </div>
                );
              })}
            </div>
          )}

          <GoalForm
            key={editing?.goalId ?? "new"}
            goal={editing}
            defaultMonth={defaultMonth}
            busy={saveGoal.isPending}
            error={saveGoal.error?.message}
            onCancel={editing ? () => setEditing(null) : undefined}
            onSave={(body) => saveGoal.mutate(body)}
          />

          <div className="card p-5">
            <h2 className="mb-3 font-semibold">All goals</h2>
            {goalList.length === 0 ? (
              <p className="text-sm text-slate-500">No goals yet.</p>
            ) : (
              <ul className="divide-y divide-slate-100">
                {goalList.map((g) => (
                  <li key={g.goalId} className="flex items-center justify-between gap-3 py-2.5">
                    <div>
                      <p className="text-sm font-medium">{monthText(g.goalMonth)}</p>
                      <p className="text-xs text-slate-500">
                        {[g.targetKwh != null && fmtKwh(g.targetKwh), g.targetCostTl != null && fmtTl(g.targetCostTl)].filter(Boolean).join(" · ")}
                        {" · alerts: "}{[g.alertAt80 && "80%", g.alertOnExceed && "exceeded", g.alertUnidentified && "unknown loads"].filter(Boolean).join(", ") || "off"}
                      </p>
                    </div>
                    <div className="flex shrink-0">
                      <button className="btn-ghost h-8 px-2" title="Edit" onClick={() => setEditing(g)}><Pencil className="h-4 w-4" /></button>
                      <ConfirmButton label={<Trash2 className="h-4 w-4 text-rose-600" />} confirmLabel="Delete this goal?" className="btn-ghost h-8 px-2" onConfirm={() => removeGoal.mutate(g.goalId)} />
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>

        <div className="card h-fit p-5">
          <div className="mb-4 flex flex-wrap items-center gap-2">
            <h2 className="font-semibold">Alerts</h2>
            {(alerts.data?.unreadCount ?? 0) > 0 && <span className="badge bg-rose-100 text-rose-700">{alerts.data!.unreadCount} unread</span>}
            <div className="ml-auto flex flex-wrap gap-2">
              <label className="flex items-center gap-2 text-sm text-slate-600">
                <input type="checkbox" className="accent-brand-600" checked={unreadOnly} onChange={(e) => setUnreadOnly(e.target.checked)} /> Unread only
              </label>
              <button className="btn-ghost h-9" onClick={() => markAll.mutate()} disabled={!alerts.data?.unreadCount}><CheckCheck className="h-4 w-4" /> Mark all read</button>
              <button className="btn-secondary h-9" onClick={() => check.mutate()} disabled={check.isPending}>
                {check.isPending ? <Spinner className="h-4 w-4" /> : <Radar className="h-4 w-4" />} Check now
              </button>
            </div>
          </div>
          {checked && <div className="mb-4"><Banner kind="info">{checked}</Banner></div>}
          {check.error && <div className="mb-4"><Banner>{check.error.message}</Banner></div>}

          {alerts.isLoading ? (
            <div className="flex justify-center py-10"><Spinner /></div>
          ) : (alerts.data?.items ?? []).length === 0 ? (
            <EmptyState icon={<BellRing className="h-6 w-6" />} title={unreadOnly ? "No unread alerts" : "No alerts yet"} text="Alerts are checked after every simulation and when you save a goal." />
          ) : (
            <ul className="space-y-2">
              {alerts.data!.items.map((a) => {
                const info = alertInfo[a.alertType];
                const Icon = info.icon;
                return (
                  <li key={a.alertId} className={`flex gap-3 rounded-xl border p-3 ${a.isRead ? "border-slate-100" : "border-brand-200 bg-brand-50/40"}`}>
                    <span className={`h-fit rounded-lg p-2 ${info.tone}`}><Icon className="h-4 w-4" /></span>
                    <div className="min-w-0 flex-1">
                      <div className="flex flex-wrap items-center gap-2 text-xs text-slate-500">
                        <span className="font-semibold text-slate-700">{info.label}</span>
                        {a.outletName && <span>· {a.outletName}</span>}
                        <span>· {fmtDateTime(a.createdAt)}</span>
                        {a.emailSent && <span className="inline-flex items-center gap-1"><Mail className="h-3 w-3" /> emailed</span>}
                      </div>
                      <p className="mt-1 text-sm text-slate-700">{a.message}</p>
                    </div>
                    <div className="flex shrink-0 items-start">
                      {!a.isRead && <button className="btn-ghost h-8 px-2 text-xs" onClick={() => markRead.mutate(a.alertId)}>Mark read</button>}
                      <button className="btn-ghost h-8 px-2" title="Delete" onClick={() => removeAlert.mutate(a.alertId)}><Trash2 className="h-4 w-4 text-slate-400" /></button>
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </div>
      </div>
    </>
  );
}

function GoalForm({ goal, defaultMonth, busy, error, onCancel, onSave }: {
  goal: Goal | null;
  defaultMonth: string;
  busy: boolean;
  error?: string;
  onCancel?: () => void;
  onSave: (body: SaveGoalRequest) => void;
}) {
  const [month, setMonth] = useState((goal?.goalMonth ?? defaultMonth).slice(0, 7));
  const [kwh, setKwh] = useState(goal?.targetKwh?.toString() ?? "");
  const [tl, setTl] = useState(goal?.targetCostTl?.toString() ?? "");
  const [flags, setFlags] = useState({ alertAt80: goal?.alertAt80 ?? true, alertOnExceed: goal?.alertOnExceed ?? true, alertUnidentified: goal?.alertUnidentified ?? true });
  useEffect(() => { if (!goal) setMonth(defaultMonth.slice(0, 7)); }, [defaultMonth, goal]);

  function submit(e: FormEvent) {
    e.preventDefault();
    onSave({ goalMonth: `${month}-01`, targetKwh: kwh ? Number(kwh) : null, targetCostTl: tl ? Number(tl) : null, ...flags });
  }

  return (
    <form onSubmit={submit} className="card space-y-4 p-5">
      <h2 className="font-semibold">{goal ? `Edit goal · ${monthText(goal.goalMonth)}` : "Set a monthly goal"}</h2>
      {error && <Banner>{error}</Banner>}
      <Field label="Month" hint="Saving again for the same month replaces its goal.">
        <input className="input" type="month" required value={month} onChange={(e) => setMonth(e.target.value)} disabled={!!goal} />
      </Field>
      <div className="grid grid-cols-2 gap-3">
        <Field label="Limit (kWh)"><input className="input" type="number" min={1} step="any" placeholder="e.g. 250" value={kwh} onChange={(e) => setKwh(e.target.value)} /></Field>
        <Field label="Limit (₺)"><input className="input" type="number" min={1} step="any" placeholder="e.g. 800" value={tl} onChange={(e) => setTl(e.target.value)} /></Field>
      </div>
      <p className="-mt-2 text-xs text-slate-400">Fill one or both.</p>
      <div className="space-y-2 text-sm">
        {([
          ["alertAt80", "Warn me at 80% of the limit"],
          ["alertOnExceed", "Warn me when the limit is exceeded"],
          ["alertUnidentified", "Warn me about unknown loads"],
        ] as const).map(([k, text]) => (
          <label key={k} className="flex items-center gap-2">
            <input type="checkbox" className="accent-brand-600" checked={flags[k]} onChange={(e) => setFlags({ ...flags, [k]: e.target.checked })} /> {text}
          </label>
        ))}
      </div>
      <div className="flex justify-end gap-2">
        {onCancel && <button type="button" className="btn-secondary" onClick={onCancel}>Cancel</button>}
        <button className="btn-primary" disabled={busy || (!kwh && !tl)}>{busy && <Spinner className="h-4 w-4 text-white" />} Save goal</button>
      </div>
      <p className="text-xs text-slate-400">Warnings also go to your email if notifications are on in your profile.</p>
    </form>
  );
}
