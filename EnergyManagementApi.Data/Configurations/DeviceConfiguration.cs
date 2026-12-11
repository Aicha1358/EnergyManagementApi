using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class DeviceConfiguration : IEntityTypeConfiguration<Device>
    {
        public void Configure(EntityTypeBuilder<Device> builder)
        {
            builder.ToTable("devices");
            builder.HasKey(p => p.DeviceId);
            builder.Property(p => p.DeviceName).HasMaxLength(100).IsRequired();
            builder.Property(p => p.Brand).HasMaxLength(60);
            builder.Property(p => p.EnergyClass).HasMaxLength(10);
            builder.Property(p => p.StandbyPowerW).HasPrecision(6, 2);
            builder.Property(p => p.AvgDailyHours).HasPrecision(4, 2);
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            builder.HasOne(p => p.House).WithMany(h => h.Devices)
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Category).WithMany()
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.Template).WithMany()
                .HasForeignKey(p => p.TemplateId).OnDelete(DeleteBehavior.SetNull);
        }
    }
}
