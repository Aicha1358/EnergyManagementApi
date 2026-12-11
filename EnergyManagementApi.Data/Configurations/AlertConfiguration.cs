using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class AlertConfiguration : IEntityTypeConfiguration<Alert>
    {
        public void Configure(EntityTypeBuilder<Alert> builder)
        {
            builder.ToTable("alerts");
            builder.HasKey(p => p.AlertId);
            builder.Property(p => p.Message).HasMaxLength(500).IsRequired();
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            builder.HasIndex(p => new { p.HouseId, p.IsRead });

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Outlet).WithMany()
                .HasForeignKey(p => p.OutletId).OnDelete(DeleteBehavior.SetNull);
        }
    }
}
