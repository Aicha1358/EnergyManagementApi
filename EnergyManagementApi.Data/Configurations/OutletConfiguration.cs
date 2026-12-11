using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class OutletConfiguration : IEntityTypeConfiguration<Outlet>
    {
        public void Configure(EntityTypeBuilder<Outlet> builder)
        {
            builder.ToTable("outlets");
            builder.HasKey(p => p.OutletId);
            builder.Property(p => p.OutletName).HasMaxLength(60).IsRequired();

            builder.HasOne(p => p.Room).WithMany(r => r.Outlets)
                .HasForeignKey(p => p.RoomId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
