using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class WhatIfActionConfiguration : IEntityTypeConfiguration<WhatIfAction>
    {
        public void Configure(EntityTypeBuilder<WhatIfAction> builder)
        {
            builder.ToTable("whatif_actions");
            builder.HasKey(p => p.ActionId);
            builder.Property(p => p.HoursReduced).HasPrecision(4, 2);

            builder.HasOne(p => p.Scenario).WithMany(s => s.WhatIfActions)
                .HasForeignKey(p => p.ScenarioId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(p => p.Device).WithMany()
                .HasForeignKey(p => p.DeviceId).OnDelete(DeleteBehavior.SetNull);
            builder.HasOne(p => p.NewTemplate).WithMany()
                .HasForeignKey(p => p.NewTemplateId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(p => p.NewTariff).WithMany()
                .HasForeignKey(p => p.NewTariffId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
