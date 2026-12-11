using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class PasswordResetConfiguration : IEntityTypeConfiguration<PasswordReset>
    {
        public void Configure(EntityTypeBuilder<PasswordReset> builder)
        {
            builder.ToTable("password_resets");
            builder.HasKey(p => p.ResetId);
            builder.Property(p => p.TokenHash).HasMaxLength(128).IsRequired();
            builder.Property(p => p.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP(6)");
            builder.HasIndex(p => p.TokenHash);

            builder.HasOne(p => p.User).WithMany(u => u.PasswordResets)
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
