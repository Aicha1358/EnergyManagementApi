using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
    {
        public void Configure(EntityTypeBuilder<RolePermission> builder)
        {
            builder.ToTable("role_permissions");
            builder.HasKey(p => new { p.RoleId, p.PermissionId });

            builder.HasOne(p => p.Role).WithMany(r => r.RolePermissions)
                .HasForeignKey(p => p.RoleId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Permission).WithMany(r => r.RolePermissions)
                .HasForeignKey(p => p.PermissionId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
