// Same keys as the API's PermissionKeys.
export const Permissions = {
  ProfileManage: "profile.manage",
  SystemOverview: "system.overview",
  UsersManage: "users.manage",
  RolesManage: "roles.manage",
  CatalogueManage: "catalogue.manage",
  HousesViewAll: "houses.view_all",
  HousesManage: "houses.manage",
  FloorPlanManage: "floorplan.manage",
  OutletsManage: "outlets.manage",
  DevicesManage: "devices.manage",
  SimulationsRun: "simulations.run",
  DashboardView: "dashboard.view",
  HeatMapView: "heatmap.view",
  ComparisonView: "comparison.view",
  ForecastView: "forecast.view",
  RecommendationsManage: "recommendations.manage",
  WhatIfUse: "whatif.use",
  GoalsManage: "goals.manage",
  ReportsView: "reports.view",
} as const;

export type Permission = (typeof Permissions)[keyof typeof Permissions];
