import { useState } from "react";
import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
import { ChevronDown, Home, LogOut, Menu, UserRound, X } from "lucide-react";
import { useAuth } from "../auth/AuthContext";
import { Permissions } from "../auth/permissions";
import { Logo } from "../components/Logo";
import { AlertsBell } from "./AlertsBell";
import { useHouse } from "./HouseContext";
import { navigation } from "./navigation";

export function AppLayout() {
  const { user, can, signOut } = useAuth();
  const { houses, house, select } = useHouse();
  const [menuOpen, setMenuOpen] = useState(false);
  const [userOpen, setUserOpen] = useState(false);
  const navigate = useNavigate();

  const groups = navigation
    .map((g) => ({ ...g, items: g.items.filter((i) => can(i.permission)) }))
    .filter((g) => g.items.length > 0);
  const initials = user?.fullName.split(" ").map((p) => p[0]).slice(0, 2).join("").toUpperCase();

  const sidebar = (
    <aside className="flex h-full w-64 flex-col bg-ink-900 text-slate-300">
      <div className="flex h-16 items-center justify-between px-5">
        <Link to="/"><Logo light /></Link>
        <button className="text-slate-400 lg:hidden" onClick={() => setMenuOpen(false)} aria-label="Close menu"><X className="h-5 w-5" /></button>
      </div>
      <nav className="flex-1 space-y-6 overflow-y-auto px-3 py-4">
        {groups.map((group) => (
          <div key={group.title}>
            <p className="mb-2 px-3 text-[11px] font-semibold uppercase tracking-wider text-slate-500">{group.title}</p>
            <ul className="space-y-0.5">
              {group.items.map((item) => (
                <li key={item.to}>
                  <NavLink
                    to={item.to}
                    end={item.to === "/admin"}
                    onClick={() => setMenuOpen(false)}
                    className={({ isActive }) =>
                      `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition ${
                        isActive ? "bg-brand-600/15 font-medium text-brand-400" : "hover:bg-white/5 hover:text-white"
                      }`}
                  >
                    <item.icon className="h-4.5 w-4.5" />
                    <span className="flex-1">{item.label}</span>
                    {item.soon && <span className="rounded bg-white/5 px-1.5 py-0.5 text-[10px] text-slate-500">soon</span>}
                  </NavLink>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </nav>
      <div className="border-t border-white/5 p-4 text-xs text-slate-500">Energy Management System</div>
    </aside>
  );

  return (
    <div className="flex h-full">
      <div className="hidden lg:block">{sidebar}</div>
      {menuOpen && (
        <div className="fixed inset-0 z-40 flex lg:hidden">
          {sidebar}
          <div className="flex-1 bg-slate-900/40" onClick={() => setMenuOpen(false)} />
        </div>
      )}

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-16 shrink-0 items-center gap-3 border-b border-slate-200 bg-white px-4 lg:px-8">
          <button className="btn-ghost p-2 lg:hidden" onClick={() => setMenuOpen(true)} aria-label="Open menu"><Menu className="h-5 w-5" /></button>

          {houses.length > 0 && (
            <label className="flex items-center gap-2 rounded-lg border border-slate-200 bg-slate-50 py-1 pl-3 pr-1">
              <Home className="h-4 w-4 text-brand-600" />
              <select
                className="max-w-56 cursor-pointer bg-transparent py-1 pr-2 text-sm font-medium text-slate-800 outline-none"
                value={house?.houseId ?? ""}
                onChange={(e) => select(Number(e.target.value))}
              >
                {houses.map((h) => <option key={h.houseId} value={h.houseId}>{h.houseName} · {h.city}</option>)}
              </select>
            </label>
          )}

          <div className="ml-auto flex items-center gap-1">
            {house && can(Permissions.GoalsManage) && <AlertsBell houseId={house.houseId} />}
            <div className="relative">
              <button className="flex items-center gap-2 rounded-lg py-1 pl-1 pr-2 hover:bg-slate-100" onClick={() => setUserOpen((o) => !o)}>
                <span className="flex h-8 w-8 items-center justify-center rounded-full bg-brand-100 text-xs font-semibold text-brand-800">{initials}</span>
                <span className="hidden text-left sm:block">
                  <span className="block text-sm font-medium leading-tight text-slate-800">{user?.fullName}</span>
                  <span className="block text-xs leading-tight text-slate-500">{user?.roleName}</span>
                </span>
                <ChevronDown className="h-4 w-4 text-slate-400" />
              </button>
              {userOpen && (
                <div className="card absolute right-0 z-40 mt-2 w-48 py-1 shadow-xl" onMouseLeave={() => setUserOpen(false)}>
                  <Link to="/profile" className="flex items-center gap-2 px-3 py-2 text-sm hover:bg-slate-50" onClick={() => setUserOpen(false)}>
                    <UserRound className="h-4 w-4" /> Profile
                  </Link>
                  <button className="flex w-full items-center gap-2 px-3 py-2 text-sm text-rose-600 hover:bg-slate-50" onClick={() => { navigate("/"); signOut(); }}>
                    <LogOut className="h-4 w-4" /> Sign out
                  </button>
                </div>
              )}
            </div>
          </div>
        </header>

        <main className="flex-1 overflow-y-auto">
          <div className="mx-auto max-w-7xl px-4 py-8 lg:px-8">
            <Outlet />
          </div>
        </main>
      </div>
    </div>
  );
}
