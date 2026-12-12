import { useEffect, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { ApiError } from "../../api/client";
import { houseApi, tariffApi } from "../../api/endpoints";
import type { HeatingType, House, HouseType, SaveHouseRequest } from "../../api/types";
import { Banner, Field, Modal, Spinner } from "../../components/ui";
import { fmtNum, words } from "../../lib/format";

const houseTypes: HouseType[] = ["Apartment", "Detached", "Duplex", "Other"];
const heatingTypes: HeatingType[] = ["NaturalGasBoiler", "CentralHeating", "ElectricHeater", "HeatPump", "AirConditioner", "Stove"];

const empty: SaveHouseRequest = { houseName: "", city: "", address: "", areaM2: 90, residentCount: 3, houseType: "Apartment", heatingType: "NaturalGasBoiler", tariffId: 1 };

export function HouseFormModal({ open, house, onClose, onSaved }: { open: boolean; house?: House | null; onClose: () => void; onSaved: (h: House) => void }) {
  const queryClient = useQueryClient();
  const { data: tariffs = [] } = useQuery({ queryKey: ["tariffs"], queryFn: tariffApi.all });
  const [form, setForm] = useState<SaveHouseRequest>(empty);
  const [errors, setErrors] = useState<Record<string, string[]>>({});

  useEffect(() => {
    if (open) {
      setForm(house ? { ...house, address: house.address ?? "" } : empty);
      setErrors({});
      save.reset();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, house]);

  const save = useMutation({
    mutationFn: (body: SaveHouseRequest) => (house ? houseApi.update(house.houseId, body) : houseApi.create(body)),
    onSuccess: (saved) => {
      queryClient.invalidateQueries({ queryKey: ["houses"] });
      onSaved(saved);
    },
    onError: (err) => err instanceof ApiError && setErrors(err.fieldErrors),
  });

  const set = <K extends keyof SaveHouseRequest>(key: K, value: SaveHouseRequest[K]) => setForm((f) => ({ ...f, [key]: value }));
  const err = (name: string) => errors[name]?.[0];
  const tariff = tariffs.find((t) => t.tariffId === form.tariffId);

  function submit(e: FormEvent) {
    e.preventDefault();
    save.mutate({ ...form, address: form.address || null });
  }

  return (
    <Modal
      open={open}
      onClose={onClose}
      wide
      title={house ? `Edit ${house.houseName}` : "Add a house"}
      footer={
        <>
          <button className="btn-secondary" onClick={onClose}>Cancel</button>
          <button className="btn-primary" form="house-form" disabled={save.isPending}>
            {save.isPending && <Spinner className="h-4 w-4 text-white" />} {house ? "Save changes" : "Add house"}
          </button>
        </>
      }
    >
      <form id="house-form" onSubmit={submit} className="grid gap-4 sm:grid-cols-2">
        {save.error && <div className="sm:col-span-2"><Banner>{(save.error as Error).message}</Banner></div>}
        <Field label="House name" error={err("HouseName")}>
          <input className="input" required maxLength={100} value={form.houseName} onChange={(e) => set("houseName", e.target.value)} placeholder="e.g. Home in Çankaya" />
        </Field>
        <Field label="City" error={err("City")} hint="Used for the weather data">
          <input className="input" required maxLength={60} value={form.city} onChange={(e) => set("city", e.target.value)} placeholder="Ankara" />
        </Field>
        <div className="sm:col-span-2">
          <Field label="Address (optional)" error={err("Address")}>
            <input className="input" maxLength={255} value={form.address ?? ""} onChange={(e) => set("address", e.target.value)} />
          </Field>
        </div>
        <Field label="Area (m²)" error={err("AreaM2")}>
          <input className="input" type="number" min={1} max={10000} step="0.1" required value={form.areaM2} onChange={(e) => set("areaM2", Number(e.target.value))} />
        </Field>
        <Field label="Residents" error={err("ResidentCount")}>
          <input className="input" type="number" min={1} max={50} required value={form.residentCount} onChange={(e) => set("residentCount", Number(e.target.value))} />
        </Field>
        <Field label="House type" error={err("HouseType")}>
          <select className="input" value={form.houseType} onChange={(e) => set("houseType", e.target.value as HouseType)}>
            {houseTypes.map((t) => <option key={t} value={t}>{words(t)}</option>)}
          </select>
        </Field>
        <Field label="Heating" error={err("HeatingType")} hint="Decides how much electric heating is simulated">
          <select className="input" value={form.heatingType} onChange={(e) => set("heatingType", e.target.value as HeatingType)}>
            {heatingTypes.map((t) => <option key={t} value={t}>{words(t)}</option>)}
          </select>
        </Field>
        <div className="sm:col-span-2">
          <Field label="Electricity tariff" error={err("TariffId")}>
            <select className="input" value={form.tariffId} onChange={(e) => set("tariffId", Number(e.target.value))}>
              {tariffs.map((t) => <option key={t.tariffId} value={t.tariffId}>{t.tariffName}</option>)}
            </select>
          </Field>
          {tariff && (
            <div className="mt-2 flex flex-wrap gap-2">
              {tariff.rates.map((r) => (
                <span key={r.rateId} className="badge bg-slate-100 text-slate-600">
                  {r.periodName} {String(r.startHour).padStart(2, "0")}:00–{String(r.endHour).padStart(2, "0")}:00 · {fmtNum(r.pricePerKwh, 2)} ₺/kWh
                </span>
              ))}
            </div>
          )}
        </div>
      </form>
    </Modal>
  );
}
