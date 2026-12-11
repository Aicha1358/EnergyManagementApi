using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class DeviceTemplateConfiguration : IEntityTypeConfiguration<DeviceTemplate>
    {
        public void Configure(EntityTypeBuilder<DeviceTemplate> builder)
        {
            builder.ToTable("device_templates");
            builder.HasKey(p => p.TemplateId);
            builder.Property(p => p.TemplateName).HasMaxLength(100).IsRequired();
            builder.Property(p => p.StandbyPowerW).HasPrecision(6, 2);
            builder.Property(p => p.AvgDailyHours).HasPrecision(4, 2);

            builder.HasOne(p => p.Category).WithMany(c => c.DeviceTemplates)
                .HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
