import {
  BarChart3, Bell, Boxes, Building2, CalendarRange, ClipboardList, FileText, Flame, Gauge, LayoutDashboard,
  Lightbulb, PlayCircle, Radar, Shield, SlidersHorizontal, TrendingUp, Users, type LucideIcon,
} from "lucide-react";
import { Permissions, type Permission } from "../auth/permissions";

export interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
  permission: Permission;
  /** Built in a later step; the route shows a placeholder until then. */
  soon?: boolean;
}

export interface NavGroup {
  title: string;
  items: NavItem[];
}

export const navigation: NavGroup[] = [
  {
    title: "Overview",
    items: [
      { to: "/dashboard", label: "Dashboard", icon: LayoutDashboard, permission: Permissions.DashboardView },
      { to: "/heat-map", label: "Heat map", icon: Flame, permission: Permissions.HeatMapView },
      { to: "/comparison", label: "Comparison", icon: CalendarRange, permission: Permissions.ComparisonView, soon: true },
      { to: "/forecast", label: "Forecast", icon: TrendingUp, permission: Permissions.ForecastView, soon: true },
    ],
  },
  {
    title: "My home",
    items: [
      { to: "/houses", label: "Houses", icon: Building2, permission: Permissions.HousesManage },
      { to: "/floor-plan", label: "Floor plan & devices", icon: Boxes, permission: Permissions.FloorPlanManage },
      { to: "/detection", label: "Device detection", icon: Radar, permission: Permissions.DevicesManage },
      { to: "/simulations", label: "Simulation", icon: PlayCircle, permission: Permissions.SimulationsRun },
    ],
  },
  {
    title: "Saving",
    items: [
      { to: "/recommendations", label: "Recommendations", icon: Lightbulb, permission: Permissions.RecommendationsManage, soon: true },
      { to: "/what-if", label: "What if?", icon: SlidersHorizontal, permission: Permissions.WhatIfUse, soon: true },
      { to: "/goals", label: "Goals & alerts", icon: Bell, permission: Permissions.GoalsManage, soon: true },
      { to: "/reports", label: "Reports", icon: FileText, permission: Permissions.ReportsView, soon: true },
    ],
  },
  {
    title: "Administration",
    items: [
      { to: "/admin", label: "System overview", icon: Gauge, permission: Permissions.SystemOverview },
      { to: "/admin/users", label: "Users", icon: Users, permission: Permissions.UsersManage, soon: true },
      { to: "/admin/roles", label: "Roles", icon: Shield, permission: Permissions.RolesManage, soon: true },
      { to: "/admin/catalogue", label: "Device catalogue", icon: ClipboardList, permission: Permissions.CatalogueManage, soon: true },
      { to: "/all-houses", label: "All houses", icon: BarChart3, permission: Permissions.HousesViewAll, soon: true },
    ],
  },
];

/** Where a user lands after signing in. */
export function homePath(can: (p: Permission) => boolean) {
  if (can(Permissions.DashboardView)) return "/dashboard";
  if (can(Permissions.SystemOverview)) return "/admin";
  return "/profile";
}
