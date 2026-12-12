import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { BarChart3, Lightbulb, Zap } from "lucide-react";
import { Logo } from "../../components/Logo";

/** Two-column page for sign-in forms: the form on the left, a short pitch on the right. */
export function AuthShell({ title, subtitle, children, footer }: { title: string; subtitle?: string; children: ReactNode; footer?: ReactNode }) {
  return (
    <div className="grid min-h-full lg:grid-cols-2">
      <div className="flex flex-col px-6 py-8 sm:px-12">
        <Link to="/"><Logo /></Link>
        <div className="mx-auto flex w-full max-w-sm flex-1 flex-col justify-center py-10">
          <h1 className="text-2xl font-semibold tracking-tight text-slate-900">{title}</h1>
          {subtitle && <p className="mt-1.5 text-sm text-slate-500">{subtitle}</p>}
          <div className="mt-8">{children}</div>
          {footer && <div className="mt-6 text-center text-sm text-slate-500">{footer}</div>}
        </div>
      </div>
      <div className="relative hidden overflow-hidden bg-ink-900 lg:block">
        <div className="absolute -right-32 -top-32 h-96 w-96 rounded-full bg-brand-600/30 blur-3xl" />
        <div className="absolute -bottom-40 -left-20 h-96 w-96 rounded-full bg-sky-500/10 blur-3xl" />
        <div className="relative flex h-full flex-col justify-center px-16 text-white">
          <h2 className="max-w-md text-3xl font-semibold leading-tight">See where every kilowatt-hour of your home goes.</h2>
          <ul className="mt-10 space-y-5 text-slate-300">
            {[
              { icon: BarChart3, text: "Hourly consumption per room, outlet and appliance" },
              { icon: Lightbulb, text: "Tariff-aware recommendations that cut your bill" },
              { icon: Zap, text: "Goals, alerts and a what-if simulator" },
            ].map(({ icon: Icon, text }) => (
              <li key={text} className="flex items-center gap-3">
                <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-white/10"><Icon className="h-4.5 w-4.5 text-brand-400" /></span>
                {text}
              </li>
            ))}
          </ul>
        </div>
      </div>
    </div>
  );
}
