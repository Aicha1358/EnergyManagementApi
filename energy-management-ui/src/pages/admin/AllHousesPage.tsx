import { useMemo, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useNavigate } from "react-router-dom";
import { Building2, Search } from "lucide-react";
import { houseApi } from "../../api/endpoints";
import { EmptyState, PageHeader, PageLoader } from "../../components/ui";
import { useAuth } from "../../auth/AuthContext";
import { Permissions } from "../../auth/permissions";
import { useHouse } from "../../layout/HouseContext";
import { fmtDate, fmtNum, words } from "../../lib/format";

/** Every house in the system, for roles that may view all houses. Opening one makes it the selected house. */
export function AllHousesPage() {
  const { select } = useHouse();
  const { can } = useAuth();
  const canOpen = can(Permissions.DashboardView);
  const navigate = useNavigate();
  const houses = useQuery({ queryKey: ["all-houses"], queryFn: houseApi.all });
  const [search, setSearch] = useState("");
  const [city, setCity] = useState("");

  const cities = useMemo(() => [...new Set((houses.data ?? []).map((h) => h.city))].sort(), [houses.data]);
  const shown = useMemo(() => {
    const q = search.trim().toLowerCase();
    return (houses.data ?? []).filter((h) => (!city || h.city === city) && (!q || h.houseName.toLowerCase().includes(q) || h.ownerName.toLowerCase().includes(q)));
  }, [houses.data, search, city]);

  if (houses.isLoading) return <PageLoader />;

  return (
    <>
      <PageHeader title="All houses" subtitle={canOpen ? "Every registered house. Open one to see its dashboard, heat map and reports." : "Every registered house in the system."} />
      <div className="card mb-5 flex flex-wrap items-end gap-3 p-4">
        <label className="relative min-w-64 flex-1">
          <span className="label">Search</span>
          <Search className="pointer-events-none absolute bottom-2.5 left-3 h-4 w-4 text-slate-400" />
          <input className="input pl-9" placeholder="House or owner" value={search} onChange={(e) => setSearch(e.target.value)} />
        </label>
        <label>
          <span className="label">City</span>
          <select className="input" value={city} onChange={(e) => setCity(e.target.value)}>
            <option value="">All cities</option>
            {cities.map((c) => <option key={c}>{c}</option>)}
          </select>
        </label>
        <span className="pb-2 text-sm text-slate-500">{shown.length} houses</span>
      </div>

      {shown.length === 0 ? (
        <div className="card"><EmptyState icon={<Building2 className="h-6 w-6" />} title="No houses match" /></div>
      ) : (
        <div className="card overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-2.5">House</th><th className="px-4 py-2.5">Owner</th><th className="px-4 py-2.5">City</th>
                <th className="px-4 py-2.5">Type</th><th className="px-4 py-2.5 text-right">Area</th><th className="px-4 py-2.5 text-right">Rooms</th>
                <th className="px-4 py-2.5 text-right">Appliances</th><th className="px-4 py-2.5">Tariff</th><th className="px-4 py-2.5">Added</th><th className="px-4 py-2.5" />
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {shown.map((h) => (
                <tr key={h.houseId} className="hover:bg-slate-50">
                  <td className="px-4 py-2.5 font-medium">{h.houseName}</td>
                  <td className="px-4 py-2.5">{h.ownerName}</td>
                  <td className="px-4 py-2.5">{h.city}</td>
                  <td className="px-4 py-2.5 text-slate-500">{words(h.houseType)} · {words(h.heatingType)}</td>
                  <td className="whitespace-nowrap px-4 py-2.5 text-right tabular-nums">{fmtNum(h.areaM2)} m²</td>
                  <td className="px-4 py-2.5 text-right tabular-nums">{h.roomCount}</td>
                  <td className="px-4 py-2.5 text-right tabular-nums">{h.deviceCount}</td>
                  <td className="px-4 py-2.5 text-slate-500">{h.tariffName}</td>
                  <td className="whitespace-nowrap px-4 py-2.5 text-xs text-slate-500">{fmtDate(h.createdAt.slice(0, 10))}</td>
                  <td className="px-4 py-2.5 text-right">
                    {canOpen && <button className="btn-secondary h-8 text-xs" onClick={() => { select(h.houseId); navigate("/dashboard"); }}>Open</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}
