import { Zap } from "lucide-react";

export function Logo({ light }: { light?: boolean }) {
  return (
    <div className="flex items-center gap-2.5">
      <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-br from-brand-400 to-brand-700 shadow-lg shadow-brand-900/20">
        <Zap className="h-5 w-5 text-white" fill="currentColor" />
      </span>
      <span className={`text-[15px] font-semibold leading-tight ${light ? "text-white" : "text-slate-900"}`}>
        Energy<span className="text-brand-500">Manager</span>
      </span>
    </div>
  );
}
