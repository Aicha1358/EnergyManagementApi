using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class EnergyReadingConfiguration : IEntityTypeConfiguration<EnergyReading>
    {
        public void Configure(EntityTypeBuilder<EnergyReading> builder)
        {
            builder.ToTable("energy_readings");
            builder.HasKey(p => p.ReadingId);
            builder.Property(p => p.ActiveKwh).HasPrecision(12, 4);
            builder.Property(p => p.StandbyKwh).HasPrecision(12, 4);
            builder.Property(p => p.TotalKwh).HasPrecision(12, 4);
            builder.Property(p => p.AvgPowerW).HasPrecision(10, 2);
            builder.Property(p => p.CostTl).HasPrecision(12, 4);

            // Dashboard, heat map and comparison queries filter by simulation/outlet and time.
            builder.HasIndex(p => new { p.SimulationId, p.ReadingTime });
            builder.HasIndex(p => new { p.OutletId, p.ReadingTime });

            builder.HasOne(p => p.Simulation).WithMany(s => s.EnergyReadings)
                .HasForeignKey(p => p.SimulationId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Outlet).WithMany()
                .HasForeignKey(p => p.OutletId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Device).WithMany()
                .HasForeignKey(p => p.DeviceId).OnDelete(DeleteBehavior.SetNull);
        }
    }
}
