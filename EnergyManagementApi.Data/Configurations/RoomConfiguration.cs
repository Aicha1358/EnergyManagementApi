using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class RoomConfiguration : IEntityTypeConfiguration<Room>
    {
        public void Configure(EntityTypeBuilder<Room> builder)
        {
            builder.ToTable("rooms");
            builder.HasKey(p => p.RoomId);
            builder.Property(p => p.RoomName).HasMaxLength(60).IsRequired();
            builder.Property(p => p.PosX).HasPrecision(5, 2);
            builder.Property(p => p.PosY).HasPrecision(5, 2);
            builder.Property(p => p.Width).HasPrecision(5, 2);
            builder.Property(p => p.Height).HasPrecision(5, 2);

            builder.HasOne(p => p.House).WithMany(h => h.Rooms)
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
