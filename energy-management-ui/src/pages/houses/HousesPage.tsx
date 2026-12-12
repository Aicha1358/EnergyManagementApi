import { useState } from "react";
import { useLocation } from "react-router-dom";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { Building2, Flame, MapPin, Pencil, Plus, Trash2, Users, Zap } from "lucide-react";
import { houseApi } from "../../api/endpoints";
import type { House } from "../../api/types";
import { Banner, ConfirmButton, EmptyState, PageHeader, PageLoader } from "../../components/ui";
import { useHouse } from "../../layout/HouseContext";
import { fmtNum, words } from "../../lib/format";
import { HouseFormModal } from "./HouseFormModal";

export function HousesPage() {
  const { houses, house: current, select, loading } = useHouse();
  const location = useLocation();
  const welcome = (location.state as { welcome?: boolean } | null)?.welcome;
  const queryClient = useQueryClient();
  const [editing, setEditing] = useState<House | null>(null);
  const [formOpen, setFormOpen] = useState(false);
  const remove = useMutation({
    mutationFn: houseApi.remove,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ["houses"] }),
  });

  const openForm = (house: House | null) => { setEditing(house); setFormOpen(true); };

  if (loading) return <PageLoader />;

  return (
    <>
      <PageHeader
        title="Houses"
        subtitle="The homes you manage. The one selected in the top bar is used on every page."
        actions={<button className="btn-primary" onClick={() => openForm(null)}><Plus className="h-4 w-4" /> Add house</button>}
      />
      {welcome && houses.length === 0 && <div className="mb-6"><Banner kind="success">Welcome! Start by adding your house.</Banner></div>}
      {remove.error && <div className="mb-4"><Banner>{(remove.error as Error).message}</Banner></div>}

      {houses.length === 0 ? (
        <EmptyState
          icon={<Building2 className="h-6 w-6" />}
          title="No houses yet"
          text="Add a house with its size, heating and electricity tariff. Rooms and appliances come next."
          action={<button className="btn-primary" onClick={() => openForm(null)}><Plus className="h-4 w-4" /> Add your first house</button>}
        />
      ) : (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          {houses.map((h) => {
            const active = h.houseId === current?.houseId;
            return (
              <div key={h.houseId} className={`card flex flex-col p-5 transition ${active ? "ring-2 ring-brand-500" : ""}`}>
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <h3 className="truncate text-lg font-semibold text-slate-900">{h.houseName}</h3>
                    <p className="mt-0.5 flex items-center gap-1 text-sm text-slate-500"><MapPin className="h-3.5 w-3.5" /> {h.city}{h.address ? ` · ${h.address}` : ""}</p>
                  </div>
                  {active ? <span className="badge bg-brand-50 text-brand-700">Selected</span> : (
                    <button className="badge bg-slate-100 text-slate-600 hover:bg-slate-200" onClick={() => select(h.houseId)}>Select</button>
                  )}
                </div>
                <dl className="mt-5 grid grid-cols-2 gap-3 text-sm">
                  <Stat icon={<Building2 className="h-4 w-4" />} label={`${words(h.houseType)}, ${fmtNum(h.areaM2)} m²`} />
                  <Stat icon={<Users className="h-4 w-4" />} label={`${h.residentCount} resident${h.residentCount === 1 ? "" : "s"}`} />
                  <Stat icon={<Flame className="h-4 w-4" />} label={words(h.heatingType)} />
                  <Stat icon={<Zap className="h-4 w-4" />} label={h.tariffName} />
                </dl>
                <div className="mt-5 flex items-center justify-between border-t border-slate-100 pt-4">
                  <span className="text-sm text-slate-500">{h.roomCount} rooms · {h.deviceCount} appliances</span>
                  <div className="flex gap-1">
                    <button className="btn-ghost p-2" onClick={() => openForm(h)} aria-label="Edit"><Pencil className="h-4 w-4" /></button>
                    <ConfirmButton
                      className="btn-ghost p-2 text-rose-600 hover:bg-rose-50"
                      label={<Trash2 className="h-4 w-4" />}
                      confirmLabel={`Delete ${h.houseName} with all its rooms, appliances and data? This cannot be undone.`}
                      busy={remove.isPending && remove.variables === h.houseId}
                      onConfirm={() => remove.mutate(h.houseId)}
                    />
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      <HouseFormModal
        open={formOpen}
        house={editing}
        onClose={() => setFormOpen(false)}
        onSaved={(saved) => { setFormOpen(false); if (!editing) select(saved.houseId); }}
      />
    </>
  );
}

function Stat({ icon, label }: { icon: React.ReactNode; label: string }) {
  return <div className="flex items-center gap-2 text-slate-600"><span className="text-slate-400">{icon}</span>{label}</div>;
}
