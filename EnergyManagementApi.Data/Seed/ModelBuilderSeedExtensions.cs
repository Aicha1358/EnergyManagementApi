using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data.Seed
{
    public static class ModelBuilderSeedExtensions
    {
        /// <summary>
        /// Reference data every installation needs: roles and permissions, tariffs and the appliance catalogue.
        /// User accounts are not seeded here because passwords must be hashed by the Business layer.
        /// </summary>
        public static void SeedReferenceData(this ModelBuilder modelBuilder)
        {
            RoleSeed.Seed(modelBuilder);
            TariffSeed.Seed(modelBuilder);
            DeviceCatalogSeed.Seed(modelBuilder);
        }
    }
}
