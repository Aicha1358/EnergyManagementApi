using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class HouseConfiguration : IEntityTypeConfiguration<House>
    {
        public void Configure(EntityTypeBuilder<House> builder)
        {
            builder.ToTable("houses");
            builder.HasKey(p => p.HouseId);
            builder.Property(p => p.HouseName).HasMaxLength(100).IsRequired();
            builder.Property(p => p.City).HasMaxLength(60).IsRequired();
            builder.Property(p => p.Address).HasMaxLength(255);
            builder.Property(p => p.AreaM2).HasPrecision(7, 2);
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            builder.HasOne(p => p.User).WithMany(u => u.Houses)
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.Tariff).WithMany()
                .HasForeignKey(p => p.TariffId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
