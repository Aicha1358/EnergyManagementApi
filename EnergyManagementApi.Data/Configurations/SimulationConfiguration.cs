using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class SimulationConfiguration : IEntityTypeConfiguration<Simulation>
    {
        public void Configure(EntityTypeBuilder<Simulation> builder)
        {
            builder.ToTable("simulations");
            builder.HasKey(p => p.SimulationId);
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.CreatedByUser).WithMany()
                .HasForeignKey(p => p.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
