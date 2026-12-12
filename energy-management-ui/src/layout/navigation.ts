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
      { to: "/comparison", label: "Comparison", icon: CalendarRange, permission: Permissions.ComparisonView },
      { to: "/forecast", label: "Forecast", icon: TrendingUp, permission: Permissions.ForecastView },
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
      { to: "/recommendations", label: "Recommendations", icon: Lightbulb, permission: Permissions.RecommendationsManage },
      { to: "/what-if", label: "What if?", icon: SlidersHorizontal, permission: Permissions.WhatIfUse },
      { to: "/goals", label: "Goals & alerts", icon: Bell, permission: Permissions.GoalsManage },
      { to: "/reports", label: "Reports", icon: FileText, permission: Permissions.ReportsView },
    ],
  },
  {
    title: "Administration",
    items: [
      { to: "/admin", label: "System overview", icon: Gauge, permission: Permissions.SystemOverview },
      { to: "/admin/users", label: "Users", icon: Users, permission: Permissions.UsersManage },
      { to: "/admin/roles", label: "Roles", icon: Shield, permission: Permissions.RolesManage },
      { to: "/admin/catalogue", label: "Device catalogue", icon: ClipboardList, permission: Permissions.CatalogueManage },
      { to: "/all-houses", label: "All houses", icon: BarChart3, permission: Permissions.HousesViewAll },
    ],
  },
];

/** Where a user lands after signing in. */
export function homePath(can: (p: Permission) => boolean) {
  if (can(Permissions.DashboardView)) return "/dashboard";
  if (can(Permissions.SystemOverview)) return "/admin";
  return "/profile";
}
