using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class PermissionConfiguration : IEntityTypeConfiguration<Permission>
    {
        public void Configure(EntityTypeBuilder<Permission> builder)
        {
            builder.ToTable("permissions");
            builder.HasKey(p => p.PermissionId);
            builder.Property(p => p.PermissionKey).HasMaxLength(100).IsRequired();
            builder.Property(p => p.Description).HasMaxLength(255);
            builder.HasIndex(p => p.PermissionKey).IsUnique();
        }
    }
}
