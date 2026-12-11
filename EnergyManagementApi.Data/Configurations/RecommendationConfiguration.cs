using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class RecommendationConfiguration : IEntityTypeConfiguration<Recommendation>
    {
        public void Configure(EntityTypeBuilder<Recommendation> builder)
        {
            builder.ToTable("recommendations");
            builder.HasKey(p => p.RecommendationId);
            builder.Property(p => p.Message).HasMaxLength(500).IsRequired();
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Device).WithMany()
                .HasForeignKey(p => p.DeviceId).OnDelete(DeleteBehavior.SetNull);
            builder.HasOne(p => p.Outlet).WithMany()
                .HasForeignKey(p => p.OutletId).OnDelete(DeleteBehavior.SetNull);
        }
    }
}
