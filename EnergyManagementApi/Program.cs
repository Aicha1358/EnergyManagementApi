using System.Text.Json.Serialization;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Extensions;
using EnergyManagementApi.Middleware;

namespace EnergyManagementApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
            builder.Services
                .AddSwaggerWithBearer()
                .AddSettings(builder.Configuration)
                .AddDataAccess(builder.Configuration)
                .AddBusinessServices()
                .AddJwtAuthentication(builder.Configuration)
                .AddFrontendCors(builder.Configuration);

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<IAdminAccountSeeder>().SeedAsync();
            }

            app.UseMiddleware<ExceptionHandlingMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseCors(ServiceCollectionExtensions.FrontendCorsPolicy);
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            await app.RunAsync();
        }
    }
}
