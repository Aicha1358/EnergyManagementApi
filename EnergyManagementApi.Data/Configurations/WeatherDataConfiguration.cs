using EnergyManagementApi.Common.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EnergyManagementApi.Data.Configurations
{
    public class WeatherDataConfiguration : IEntityTypeConfiguration<WeatherData>
    {
        public void Configure(EntityTypeBuilder<WeatherData> builder)
        {
            builder.ToTable("weather_data");
            builder.HasKey(p => p.WeatherId);
            builder.Property(p => p.City).HasMaxLength(60).IsRequired();
            builder.Property(p => p.AvgTempC).HasPrecision(5, 2);
            builder.Property(p => p.MinTempC).HasPrecision(5, 2);
            builder.Property(p => p.MaxTempC).HasPrecision(5, 2);
            builder.HasIndex(p => new { p.City, p.RecordDate }).IsUnique();
        }
    }
}
