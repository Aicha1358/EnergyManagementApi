using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class DeviceCategoryConfiguration : IEntityTypeConfiguration<DeviceCategory>
    {
        public void Configure(EntityTypeBuilder<DeviceCategory> builder)
        {
            builder.ToTable("device_categories");
            builder.HasKey(p => p.CategoryId);
            builder.Property(p => p.CategoryName).HasMaxLength(60).IsRequired();
            builder.Property(p => p.Description).HasMaxLength(255);
        }
    }
}
