using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class TariffRateConfiguration : IEntityTypeConfiguration<TariffRate>
    {
        public void Configure(EntityTypeBuilder<TariffRate> builder)
        {
            builder.ToTable("tariff_rates");
            builder.HasKey(p => p.RateId);
            builder.Property(p => p.PeriodName).HasMaxLength(50).IsRequired();
            builder.Property(p => p.PricePerKwh).HasPrecision(8, 4);

            builder.HasOne(p => p.Tariff).WithMany(t => t.TariffRates)
                .HasForeignKey(p => p.TariffId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
