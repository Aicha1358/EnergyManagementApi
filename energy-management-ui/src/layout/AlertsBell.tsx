import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { AlertTriangle, Bell, CheckCheck, Plug, Target, TrendingUp } from "lucide-react";
import { alertApi } from "../api/endpoints";
import type { AlertType } from "../api/types";
import { fmtDateTime } from "../lib/format";

const alertIcon: Record<AlertType, typeof Bell> = {
  GoalReached80: Target,
  GoalExceeded: AlertTriangle,
  AbnormalConsumption: TrendingUp,
  UnidentifiedLoad: Plug,
};

export function AlertsBell({ houseId }: { houseId: number }) {
  const [open, setOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  const queryClient = useQueryClient();
  const { data } = useQuery({ queryKey: ["alerts", houseId], queryFn: () => alertApi.byHouse(houseId), refetchInterval: 60_000 });
  const markAll = useMutation({
    mutationFn: () => alertApi.markAllRead(houseId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["alerts", houseId] }),
  });

  useEffect(() => {
    const close = (e: MouseEvent) => ref.current && !ref.current.contains(e.target as Node) && setOpen(false);
    document.addEventListener("mousedown", close);
    return () => document.removeEventListener("mousedown", close);
  }, []);

  const unread = data?.unreadCount ?? 0;
  const latest = data?.items.slice(0, 6) ?? [];

  return (
    <div className="relative" ref={ref}>
      <button className="btn-ghost relative p-2" onClick={() => setOpen((o) => !o)} aria-label="Alerts">
        <Bell className="h-5 w-5" />
        {unread > 0 && (
          <span className="absolute -right-0.5 -top-0.5 flex h-4.5 min-w-4.5 items-center justify-center rounded-full bg-rose-500 px-1 text-[10px] font-semibold text-white">
            {unread > 99 ? "99+" : unread}
          </span>
        )}
      </button>
      {open && (
        <div className="card absolute right-0 z-40 mt-2 w-96 overflow-hidden shadow-xl">
          <div className="flex items-center justify-between border-b border-slate-100 px-4 py-3">
            <span className="text-sm font-semibold text-slate-900">Alerts</span>
            {unread > 0 && (
              <button className="flex items-center gap-1 text-xs font-medium text-brand-700 hover:underline" onClick={() => markAll.mutate()}>
                <CheckCheck className="h-3.5 w-3.5" /> Mark all read
              </button>
            )}
          </div>
          <div className="max-h-96 overflow-y-auto">
            {latest.length === 0 && <p className="px-4 py-8 text-center text-sm text-slate-500">No alerts yet.</p>}
            {latest.map((alert) => {
              const Icon = alertIcon[alert.alertType];
              return (
                <div key={alert.alertId} className={`flex gap-3 border-b border-slate-50 px-4 py-3 ${alert.isRead ? "" : "bg-brand-50/40"}`}>
                  <Icon className={`mt-0.5 h-4 w-4 shrink-0 ${alert.alertType === "GoalExceeded" ? "text-rose-500" : "text-amber-500"}`} />
                  <div className="min-w-0">
                    <p className="text-sm text-slate-700">{alert.message}</p>
                    <p className="mt-0.5 text-xs text-slate-400">{fmtDateTime(alert.createdAt)}</p>
                  </div>
                </div>
              );
            })}
          </div>
          <Link to="/goals" className="block border-t border-slate-100 px-4 py-2.5 text-center text-sm font-medium text-brand-700 hover:bg-slate-50" onClick={() => setOpen(false)}>
            See all alerts
          </Link>
        </div>
      )}
    </div>
  );
}
