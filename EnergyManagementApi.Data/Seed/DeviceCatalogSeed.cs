using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data.Seed
{
    public static class DeviceCatalogSeed
    {
        private static readonly (int Id, string Name, string Description)[] Categories =
        {
            (1, "Refrigeration", "Fridges and freezers"),
            (2, "Laundry", "Washing, drying and ironing"),
            (3, "Kitchen", "Cooking and small kitchen appliances"),
            (4, "Climate", "Heating, cooling and water heating"),
            (5, "Lighting", "Lighting circuits"),
            (6, "Entertainment", "TV and gaming"),
            (7, "Computing", "Computers, network devices and chargers"),
            (8, "Personal care", "Hair dryers and similar"),
            (9, "Cleaning", "Vacuum cleaners and similar")
        };

        // Id, category, name, rated W, min W, max W, standby W, avg daily hours, shiftable, portable.
        // Min/max form the power range used by power-signature detection.
        private static readonly (int Id, int CategoryId, string Name, int Rated, int Min, int Max, decimal Standby, decimal Hours, bool Shiftable, bool Portable)[] Templates =
        {
            (1, 1, "Refrigerator", 150, 80, 250, 1.0m, 8.0m, false, false),
            (2, 1, "Deep freezer", 120, 70, 200, 1.0m, 9.0m, false, false),
            (3, 2, "Washing machine", 2000, 400, 2400, 1.0m, 1.0m, true, false),
            (4, 2, "Tumble dryer", 2500, 1800, 3000, 1.0m, 0.7m, true, false),
            (5, 2, "Iron", 2200, 1800, 2600, 0.0m, 0.3m, false, true),
            (6, 3, "Dishwasher", 1800, 1200, 2200, 1.0m, 1.2m, true, false),
            (7, 3, "Oven", 2400, 2000, 3000, 2.0m, 0.8m, false, false),
            (8, 3, "Microwave", 1000, 700, 1300, 2.0m, 0.3m, false, true),
            (9, 3, "Electric kettle", 2000, 1800, 2400, 0.0m, 0.3m, false, true),
            (10, 3, "Toaster", 900, 700, 1200, 0.0m, 0.2m, false, true),
            (11, 4, "Air conditioner", 1200, 800, 2500, 3.0m, 4.0m, false, false),
            (12, 4, "Electric heater", 2000, 1000, 2500, 0.0m, 4.0m, false, true),
            (13, 4, "Electric water heater", 2000, 1500, 3000, 0.0m, 2.0m, true, false),
            (14, 5, "LED lighting circuit", 60, 10, 200, 0.0m, 6.0m, false, false),
            (15, 6, "Television", 120, 60, 250, 1.0m, 5.0m, false, false),
            (16, 6, "Game console", 150, 80, 220, 2.0m, 2.0m, false, true),
            (17, 7, "Desktop computer", 200, 80, 400, 3.0m, 5.0m, false, false),
            (18, 7, "Laptop", 60, 30, 100, 1.0m, 6.0m, false, true),
            (19, 7, "Router / modem", 12, 6, 20, 0.0m, 24.0m, false, false),
            (20, 7, "Phone charger", 10, 5, 25, 0.3m, 3.0m, false, true),
            (21, 8, "Hair dryer", 1800, 1200, 2200, 0.0m, 0.2m, false, true),
            (22, 9, "Vacuum cleaner", 1400, 700, 2000, 0.0m, 0.3m, false, true)
        };

        public static void Seed(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<DeviceCategory>().HasData(
                Categories.Select(c => new DeviceCategory { CategoryId = c.Id, CategoryName = c.Name, Description = c.Description }));

            modelBuilder.Entity<DeviceTemplate>().HasData(
                Templates.Select(t => new DeviceTemplate
                {
                    TemplateId = t.Id,
                    CategoryId = t.CategoryId,
                    TemplateName = t.Name,
                    RatedPowerW = t.Rated,
                    MinPowerW = t.Min,
                    MaxPowerW = t.Max,
                    StandbyPowerW = t.Standby,
                    AvgDailyHours = t.Hours,
                    IsShiftable = t.Shiftable,
                    IsPortable = t.Portable
                }));
        }
    }
}
