/** Brand mark (house, consumption pulse, leaf) with the product name. */
export function Logo({ light }: { light?: boolean }) {
  return (
    <div className="flex items-center gap-2.5">
      <span className={`flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-white ${light ? "shadow-lg shadow-black/20" : "ring-1 ring-slate-200"}`}>
        <img src="/logo.svg" alt="" className="h-8 w-8 object-contain" />
      </span>
      <span className={`text-[15px] font-semibold leading-tight ${light ? "text-white" : "text-slate-900"}`}>
        Energy<span className="text-brand-500">Manager</span>
      </span>
    </div>
  );
}
