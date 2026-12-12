import { useQuery } from "@tanstack/react-query";
import { Activity, Building2, Lightbulb, Users } from "lucide-react";
import { overviewApi } from "../../api/endpoints";
import { Banner, KpiCard, PageHeader, PageLoader } from "../../components/ui";
import { fmtDate, fmtDateTime, fmtKwh, fmtNum, fmtTl, words } from "../../lib/format";

export function AdminOverviewPage() {
  const { data: o, isLoading, error } = useQuery({ queryKey: ["system-overview"], queryFn: overviewApi.system });
  if (isLoading) return <PageLoader />;
  if (error || !o) return <Banner>{(error as Error)?.message ?? "Could not load the overview."}</Banner>;

  return (
    <>
      <PageHeader title="System overview" subtitle="Everything in the system at a glance." />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard label="Users" value={fmtNum(o.userCount)} sub={`${fmtNum(o.activeUserCount)} active · ${fmtNum(o.newUsersLast30Days)} new in 30 days`} icon={<Users className="h-5 w-5" />} />
        <KpiCard label="Houses" value={fmtNum(o.houseCount)} sub={`${fmtNum(o.roomCount)} rooms · ${fmtNum(o.applianceCount)} appliances`} icon={<Building2 className="h-5 w-5" />} tone="sky" />
        <KpiCard label="Simulations" value={fmtNum(o.simulationCount)} sub={`${fmtNum(o.readingCount)} readings · ${fmtKwh(o.simulatedKwh, 0)}`} icon={<Activity className="h-5 w-5" />} tone="violet" />
        <KpiCard label="Recommendations" value={fmtNum(o.pendingRecommendationCount + o.appliedRecommendationCount)} sub={`${fmtNum(o.appliedRecommendationCount)} applied · ${fmtTl(o.appliedSavingTl, 0)}/month`} icon={<Lightbulb className="h-5 w-5" />} tone="amber" />
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-3">
        <div className="card p-5">
          <h2 className="mb-4 font-semibold text-slate-900">Users by role</h2>
          <Bars items={o.usersByRole} total={o.userCount} />
          <h2 className="mb-4 mt-6 font-semibold text-slate-900">Houses by city</h2>
          <Bars items={o.housesByCity} total={o.houseCount} />
        </div>
        <div className="card overflow-hidden lg:col-span-2">
          <div className="border-b border-slate-100 px-5 py-4"><h2 className="font-semibold text-slate-900">Newest users</h2></div>
          <table className="w-full text-sm">
            <tbody className="divide-y divide-slate-100">
              {o.recentUsers.map((u) => (
                <tr key={u.userId}>
                  <td className="px-5 py-3"><div className="font-medium text-slate-800">{u.fullName}</div><div className="text-xs text-slate-400">{u.email}</div></td>
                  <td className="px-3 py-3 text-slate-600">{u.roleName}</td>
                  <td className="px-3 py-3"><span className={`badge ${u.isActive ? "bg-emerald-50 text-emerald-700" : "bg-slate-100 text-slate-500"}`}>{u.isActive ? "Active" : "Inactive"}</span></td>
                  <td className="px-5 py-3 text-right text-xs text-slate-500">joined {fmtDateTime(u.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <div className="border-y border-slate-100 px-5 py-4"><h2 className="font-semibold text-slate-900">Latest simulations</h2></div>
          <table className="w-full text-sm">
            <tbody className="divide-y divide-slate-100">
              {o.recentSimulations.map((s) => (
                <tr key={s.simulationId}>
                  <td className="px-5 py-3 font-medium text-slate-800">{s.houseName}</td>
                  <td className="px-3 py-3 text-slate-600">{fmtDate(s.startDate)} – {fmtDate(s.endDate)}</td>
                  <td className="px-3 py-3 text-slate-600">{words(s.scenario)}</td>
                  <td className="px-5 py-3 text-right"><span className={`badge ${s.status === "Completed" ? "bg-emerald-50 text-emerald-700" : s.status === "Failed" ? "bg-rose-50 text-rose-700" : "bg-slate-100 text-slate-600"}`}>{s.status}</span></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
      <p className="mt-6 text-xs text-slate-400">{fmtNum(o.catalogueModelCount)} catalogue models · {fmtNum(o.savedScenarioCount)} saved what-if scenarios · {fmtNum(o.alertCount)} alerts ({fmtNum(o.unreadAlertCount)} unread) · {fmtNum(o.failedSimulationCount)} failed simulations</p>
    </>
  );
}

function Bars({ items, total }: { items: { name: string; count: number }[]; total: number }) {
  return (
    <ul className="space-y-3">
      {items.map((i) => (
        <li key={i.name}>
          <div className="mb-1 flex justify-between text-sm"><span className="text-slate-700">{i.name}</span><span className="tabular-nums text-slate-500">{fmtNum(i.count)}</span></div>
          <div className="h-2 overflow-hidden rounded-full bg-slate-100"><div className="h-full rounded-full bg-brand-500" style={{ width: `${total ? (i.count * 100) / total : 0}%` }} /></div>
        </li>
      ))}
    </ul>
  );
}
