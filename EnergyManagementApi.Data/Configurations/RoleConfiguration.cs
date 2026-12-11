using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.ToTable("roles");
            builder.HasKey(p => p.RoleId);
            builder.Property(p => p.RoleName).HasMaxLength(50).IsRequired();
            builder.HasIndex(p => p.RoleName).IsUnique();
        }
    }
}
