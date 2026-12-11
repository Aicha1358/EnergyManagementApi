namespace EnergyManagementApi.Common.Constants
{
    /// <summary>
    /// Keys stored in the permissions table and carried as "permission" claims in the access token.
    /// </summary>
    public static class PermissionKeys
    {
        public const string ClaimType = "permission";

        public const string ProfileManage = "profile.manage";
        public const string SystemOverview = "system.overview";
        public const string UsersManage = "users.manage";
        public const string RolesManage = "roles.manage";
        public const string CatalogueManage = "catalogue.manage";
        public const string HousesViewAll = "houses.view_all";
        public const string HousesManage = "houses.manage";
        public const string FloorPlanManage = "floorplan.manage";
        public const string OutletsManage = "outlets.manage";
        public const string DevicesManage = "devices.manage";
        public const string SimulationsRun = "simulations.run";
        public const string DashboardView = "dashboard.view";
        public const string HeatMapView = "heatmap.view";
        public const string ComparisonView = "comparison.view";
        public const string ForecastView = "forecast.view";
        public const string RecommendationsManage = "recommendations.manage";
        public const string WhatIfUse = "whatif.use";
        public const string GoalsManage = "goals.manage";
        public const string ReportsView = "reports.view";
    }
}
