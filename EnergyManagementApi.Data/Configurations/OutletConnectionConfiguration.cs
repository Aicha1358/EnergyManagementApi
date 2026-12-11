using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class OutletConnectionConfiguration : IEntityTypeConfiguration<OutletConnection>
    {
        public void Configure(EntityTypeBuilder<OutletConnection> builder)
        {
            builder.ToTable("outlet_connections");
            builder.HasKey(p => p.ConnectionId);
            builder.Property(p => p.Confidence).HasPrecision(5, 4);
            builder.HasIndex(p => new { p.OutletId, p.UnpluggedAt });

            builder.HasOne(p => p.Outlet).WithMany(o => o.OutletConnections)
                .HasForeignKey(p => p.OutletId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Device).WithMany(d => d.OutletConnections)
                .HasForeignKey(p => p.DeviceId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
