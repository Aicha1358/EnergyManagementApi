using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class ForecastConfiguration : IEntityTypeConfiguration<Forecast>
    {
        public void Configure(EntityTypeBuilder<Forecast> builder)
        {
            builder.ToTable("forecasts");
            builder.HasKey(p => p.ForecastId);
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            builder.HasIndex(p => new { p.HouseId, p.ForecastDate }).IsUnique();

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
