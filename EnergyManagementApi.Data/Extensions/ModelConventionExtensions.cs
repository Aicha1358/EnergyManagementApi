using System.Text;
using Microsoft.EntityFrameworkCore;

namespace EnergyManagementApi.Data.Extensions
{
    public static class ModelConventionExtensions
    {
        private const int EnumMaxLength = 32;

        /// <summary>
        /// Registers a string conversion for every enum declared in the given assembly.
        /// </summary>
        public static void StoreEnumsAsStrings(this ModelConfigurationBuilder builder, System.Reflection.Assembly assembly)
        {
            foreach (var enumType in assembly.GetTypes().Where(t => t.IsEnum))
            {
                builder.Properties(enumType).HaveConversion<string>().HaveMaxLength(EnumMaxLength);
                builder.Properties(typeof(Nullable<>).MakeGenericType(enumType)).HaveConversion<string>().HaveMaxLength(EnumMaxLength);
            }
        }

        /// <summary>
        /// Maps PascalCase properties to the snake_case column names used in the report (HouseId -> house_id).
        /// Columns that already have an explicit name are left untouched.
        /// </summary>
        public static void ApplySnakeCaseColumnNames(this ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entity.GetProperties())
                {
                    if (property.FindAnnotation("Relational:ColumnName") is null)
                    {
                        property.SetColumnName(ToSnakeCase(property.Name));
                    }
                }
            }
        }

        public static string ToSnakeCase(string name)
        {
            var builder = new StringBuilder(name.Length + 8);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (char.IsUpper(c) && i > 0)
                {
                    builder.Append('_');
                }
                builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }
    }
}
