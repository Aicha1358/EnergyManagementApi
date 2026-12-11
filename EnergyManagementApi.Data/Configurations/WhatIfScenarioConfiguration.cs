using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class WhatIfScenarioConfiguration : IEntityTypeConfiguration<WhatIfScenario>
    {
        public void Configure(EntityTypeBuilder<WhatIfScenario> builder)
        {
            builder.ToTable("whatif_scenarios");
            builder.HasKey(p => p.ScenarioId);
            builder.Property(p => p.ScenarioName).HasMaxLength(100).IsRequired();
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.BaseSimulation).WithMany()
                .HasForeignKey(p => p.BaseSimulationId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.User).WithMany()
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
