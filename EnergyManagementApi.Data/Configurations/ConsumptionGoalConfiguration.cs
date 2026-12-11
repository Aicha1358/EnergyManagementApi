using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class ConsumptionGoalConfiguration : IEntityTypeConfiguration<ConsumptionGoal>
    {
        public void Configure(EntityTypeBuilder<ConsumptionGoal> builder)
        {
            builder.ToTable("consumption_goals");
            builder.HasKey(p => p.GoalId);
            builder.Property(p => p.AlertAt80).HasColumnName("alert_at_80");
            builder.HasIndex(p => new { p.HouseId, p.GoalMonth }).IsUnique();

            builder.HasOne(p => p.House).WithMany()
                .HasForeignKey(p => p.HouseId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
