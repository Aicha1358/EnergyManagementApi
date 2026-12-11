using EnergyManagementApi.Common.Model;
using EnergyManagementApi.Data.Extensions;
using EnergyManagementApi.Data.Seed;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data
{
    public class EnergyManagementContext : DbContext
    {
        public EnergyManagementContext(DbContextOptions<EnergyManagementContext> options) : base(options)
        {
        }

        // Users and roles
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<User> Users => Set<User>();
        public DbSet<PasswordReset> PasswordResets => Set<PasswordReset>();

        // Tariff
        public DbSet<Tariff> Tariffs => Set<Tariff>();
        public DbSet<TariffRate> TariffRates => Set<TariffRate>();

        // House and rooms
        public DbSet<House> Houses => Set<House>();
        public DbSet<Room> Rooms => Set<Room>();

        // Appliances and outlets
        public DbSet<DeviceCategory> DeviceCategories => Set<DeviceCategory>();
        public DbSet<DeviceTemplate> DeviceTemplates => Set<DeviceTemplate>();
        public DbSet<Device> Devices => Set<Device>();
        public DbSet<Outlet> Outlets => Set<Outlet>();
        public DbSet<OutletConnection> OutletConnections => Set<OutletConnection>();

        // Simulation and readings
        public DbSet<Simulation> Simulations => Set<Simulation>();
        public DbSet<EnergyReading> EnergyReadings => Set<EnergyReading>();
        public DbSet<WeatherData> WeatherData => Set<WeatherData>();

        // Analysis
        public DbSet<Forecast> Forecasts => Set<Forecast>();
        public DbSet<ConsumptionGoal> ConsumptionGoals => Set<ConsumptionGoal>();
        public DbSet<Recommendation> Recommendations => Set<Recommendation>();
        public DbSet<Alert> Alerts => Set<Alert>();

        // What If? simulator
        public DbSet<WhatIfScenario> WhatIfScenarios => Set<WhatIfScenario>();
        public DbSet<WhatIfAction> WhatIfActions => Set<WhatIfAction>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // Money and kWh totals; finer-grained columns override this in their configuration.
            configurationBuilder.Properties<decimal>().HavePrecision(10, 2);
            configurationBuilder.Properties<decimal?>().HavePrecision(10, 2);

            // Store every enum as readable text instead of an integer.
            configurationBuilder.StoreEnumsAsStrings(typeof(Common.Enum.RoomType).Assembly);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(EnergyManagementContext).Assembly);
            modelBuilder.ApplySnakeCaseColumnNames();
            modelBuilder.SeedReferenceData();
        }
    }
}
