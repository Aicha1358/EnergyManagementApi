import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { useQuery } from "@tanstack/react-query";
import { houseApi } from "../api/endpoints";
import type { House } from "../api/types";
import { useAuth } from "../auth/AuthContext";
import { Permissions } from "../auth/permissions";

const SELECTED_KEY = "ems.house";

interface HouseState {
  houses: House[];
  house: House | null;
  loading: boolean;
  select: (houseId: number) => void;
}

const HouseContext = createContext<HouseState | null>(null);

/** The house every page works on, chosen in the top bar and remembered between visits. */
export function HouseProvider({ children }: { children: ReactNode }) {
  const { can } = useAuth();
  const viewAll = can(Permissions.HousesViewAll) && !can(Permissions.HousesManage);
  const { data: houses = [], isLoading } = useQuery({
    queryKey: ["houses", viewAll ? "all" : "mine"],
    queryFn: viewAll ? houseApi.all : houseApi.mine,
  });
  const [selectedId, setSelectedId] = useState<number | null>(() => Number(localStorage.getItem(SELECTED_KEY)) || null);

  useEffect(() => {
    if (houses.length > 0 && !houses.some((h) => h.houseId === selectedId)) setSelectedId(houses[0].houseId);
  }, [houses, selectedId]);

  const value = useMemo<HouseState>(() => ({
    houses,
    house: houses.find((h) => h.houseId === selectedId) ?? null,
    loading: isLoading,
    select: (id) => {
      localStorage.setItem(SELECTED_KEY, String(id));
      setSelectedId(id);
    },
  }), [houses, selectedId, isLoading]);

  return <HouseContext.Provider value={value}>{children}</HouseContext.Provider>;
}

export function useHouse() {
  const context = useContext(HouseContext);
  if (!context) throw new Error("useHouse must be used inside HouseProvider");
  return context;
}
