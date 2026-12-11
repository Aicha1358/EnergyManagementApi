using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class TariffConfiguration : IEntityTypeConfiguration<Tariff>
    {
        public void Configure(EntityTypeBuilder<Tariff> builder)
        {
            builder.ToTable("tariffs");
            builder.HasKey(p => p.TariffId);
            builder.Property(p => p.TariffName).HasMaxLength(50).IsRequired();
            builder.Property(p => p.Description).HasMaxLength(255);
        }
    }
}
