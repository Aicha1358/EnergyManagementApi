using EnergyManagementApi.Common.Constants;
using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data.Seed
{
    public static class RoleSeed
    {
        public const int AdminRoleId = 1;
        public const int HomeownerRoleId = 2;

        private static readonly (int Id, string Key, string Description)[] PermissionList =
        {
            (1, PermissionKeys.ProfileManage, "View and update own profile"),
            (2, PermissionKeys.SystemOverview, "View the admin system overview"),
            (3, PermissionKeys.UsersManage, "List, add, activate and deactivate users"),
            (4, PermissionKeys.RolesManage, "Edit role permissions"),
            (5, PermissionKeys.CatalogueManage, "Manage device categories and templates"),
            (6, PermissionKeys.HousesViewAll, "View any house read-only for support"),
            (7, PermissionKeys.HousesManage, "Add, edit and delete own houses"),
            (8, PermissionKeys.FloorPlanManage, "Draw rooms on the floor plan"),
            (9, PermissionKeys.OutletsManage, "Manage outlets"),
            (10, PermissionKeys.DevicesManage, "Manage appliances and outlet connections"),
            (11, PermissionKeys.SimulationsRun, "Run consumption simulations"),
            (12, PermissionKeys.DashboardView, "View the dashboard"),
            (13, PermissionKeys.HeatMapView, "View the floor plan heat map"),
            (14, PermissionKeys.ComparisonView, "Compare this month with last month"),
            (15, PermissionKeys.ForecastView, "View the consumption forecast"),
            (16, PermissionKeys.RecommendationsManage, "View, apply and reject recommendations"),
            (17, PermissionKeys.WhatIfUse, "Use the What If? simulator"),
            (18, PermissionKeys.GoalsManage, "Set goals and manage alerts"),
            (19, PermissionKeys.ReportsView, "Create and print reports")
        };

        private static readonly int[] AdminPermissionIds = { 1, 2, 3, 4, 5, 6 };
        private static readonly int[] HomeownerPermissionIds = { 1, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19 };

        public static void Seed(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Role>().HasData(
                new Role { RoleId = AdminRoleId, RoleName = RoleNames.Admin },
                new Role { RoleId = HomeownerRoleId, RoleName = RoleNames.Homeowner });

            modelBuilder.Entity<Permission>().HasData(
                PermissionList.Select(p => new Permission { PermissionId = p.Id, PermissionKey = p.Key, Description = p.Description }));

            modelBuilder.Entity<RolePermission>().HasData(
                AdminPermissionIds.Select(id => new RolePermission { RoleId = AdminRoleId, PermissionId = id })
                    .Concat(HomeownerPermissionIds.Select(id => new RolePermission { RoleId = HomeownerRoleId, PermissionId = id })));
        }
    }
}
