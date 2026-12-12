import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowRight, Bell, CloudSun, Flame, LayoutDashboard, Lightbulb, Plug, Radar, SlidersHorizontal,
} from "lucide-react";
import { overviewApi } from "../../api/endpoints";
import { useAuth } from "../../auth/AuthContext";
import { Logo } from "../../components/Logo";
import { homePath } from "../../layout/navigation";
import { fmtNum } from "../../lib/format";

const features = [
  { icon: LayoutDashboard, title: "Live dashboard", text: "Daily, weekly and monthly use and cost, with your top-consuming appliances." },
  { icon: Flame, title: "Floor-plan heat map", text: "Draw your rooms and see by colour which one uses the most energy." },
  { icon: Plug, title: "Outlet-level metering", text: "Measure every outlet; appliances can move between outlets freely." },
  { icon: Radar, title: "Power-signature detection", text: "An unknown load on a free outlet is matched to the catalogue by the power it draws." },
  { icon: CloudSun, title: "Weather-based forecast", text: "Next week's use forecast from real temperatures (Open-Meteo)." },
  { icon: Lightbulb, title: "Tariff-aware advice", text: "Shift loads to cheap hours, pick the right tariff, cut standby, replace old appliances." },
  { icon: SlidersHorizontal, title: "What if?", text: "Flip switches and sliders and see the bill change instantly." },
  { icon: Bell, title: "Goals & alerts", text: "Set a monthly goal and get an alert and an email before you overshoot." },
];

export function HomePage() {
  const { user, can } = useAuth();
  const { data: stats } = useQuery({ queryKey: ["home-stats"], queryFn: overviewApi.home });

  return (
    <div className="min-h-full bg-white">
      <header className="relative overflow-hidden bg-ink-900 text-white">
        <div className="absolute -right-40 -top-40 h-[32rem] w-[32rem] rounded-full bg-brand-600/30 blur-3xl" />
        <div className="absolute -bottom-52 left-10 h-96 w-96 rounded-full bg-sky-500/10 blur-3xl" />
        <nav className="relative mx-auto flex max-w-6xl items-center justify-between px-6 py-5">
          <Logo light />
          <div className="flex items-center gap-2">
            {user ? (
              <Link to={homePath(can)} className="btn-primary">Open the app <ArrowRight className="h-4 w-4" /></Link>
            ) : (
              <>
                <Link to="/login" className="btn text-slate-200 hover:bg-white/10">Sign in</Link>
                <Link to="/register" className="btn-primary">Get started</Link>
              </>
            )}
          </div>
        </nav>
        <div className="relative mx-auto grid max-w-6xl items-center gap-12 px-6 pb-24 pt-14 lg:grid-cols-2">
          <div>
            <span className="badge bg-brand-500/15 text-brand-300">Smart home energy management</span>
            <h1 className="mt-5 text-4xl font-semibold leading-tight tracking-tight sm:text-5xl">
              Know your home's energy. <span className="text-brand-400">Pay less for it.</span>
            </h1>
            <p className="mt-5 max-w-xl text-lg text-slate-300">
              Model your home room by room, simulate hourly consumption with real weather and get recommendations
              tailored to your electricity tariff.
            </p>
            <div className="mt-8 flex flex-wrap gap-3">
              <Link to={user ? homePath(can) : "/register"} className="btn-primary px-5 py-3 text-base">
                {user ? "Go to dashboard" : "Create a free account"} <ArrowRight className="h-4 w-4" />
              </Link>
              {!user && <Link to="/login" className="btn border border-white/15 px-5 py-3 text-base text-white hover:bg-white/10">I have an account</Link>}
            </div>
          </div>
          <div className="grid grid-cols-2 gap-4">
            {[
              { value: fmtNum(stats?.houseCount), label: "homes modelled" },
              { value: fmtNum(stats?.applianceCount), label: "appliances tracked" },
              { value: stats ? `${fmtNum(stats.simulatedKwh)} kWh` : "–", label: "consumption simulated" },
              { value: stats ? `${fmtNum(stats.appliedSavingTl)} ₺` : "–", label: "monthly savings applied" },
            ].map((s) => (
              <div key={s.label} className="rounded-2xl border border-white/10 bg-white/5 p-5 backdrop-blur">
                <div className="text-2xl font-semibold text-white">{s.value}</div>
                <div className="mt-1 text-sm text-slate-400">{s.label}</div>
              </div>
            ))}
          </div>
        </div>
      </header>

      <section className="mx-auto max-w-6xl px-6 py-20">
        <div className="max-w-2xl">
          <h2 className="text-3xl font-semibold tracking-tight text-slate-900">Everything you need to understand your consumption</h2>
          <p className="mt-3 text-slate-500">From drawing the floor plan to printing a monthly report.</p>
        </div>
        <div className="mt-12 grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
          {features.map(({ icon: Icon, title, text }) => (
            <div key={title} className="card p-5 transition hover:-translate-y-0.5 hover:shadow-md">
              <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-50 text-brand-600"><Icon className="h-5 w-5" /></span>
              <h3 className="mt-4 font-semibold text-slate-900">{title}</h3>
              <p className="mt-1.5 text-sm text-slate-500">{text}</p>
            </div>
          ))}
        </div>
      </section>

      <section className="bg-slate-50">
        <div className="mx-auto grid max-w-6xl gap-8 px-6 py-16 md:grid-cols-3">
          {[
            { step: "1", title: "Describe your home", text: "Add rooms, outlets and appliances; power values come from the catalogue." },
            { step: "2", title: "Simulate a period", text: "Choose a scenario (normal, winter, summer, holiday, saving) and dates." },
            { step: "3", title: "Act on the advice", text: "Follow recommendations, try what-if changes and track your goal." },
          ].map((s) => (
            <div key={s.step} className="flex gap-4">
              <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-brand-600 text-sm font-semibold text-white">{s.step}</span>
              <div>
                <h3 className="font-semibold text-slate-900">{s.title}</h3>
                <p className="mt-1 text-sm text-slate-500">{s.text}</p>
              </div>
            </div>
          ))}
        </div>
      </section>

      <footer className="border-t border-slate-100">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-6 py-8 text-sm text-slate-500">
          <Logo />
          <span>Energy Management System · course project</span>
        </div>
      </footer>
    </div>
  );
}
