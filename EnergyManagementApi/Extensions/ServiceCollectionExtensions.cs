using System.Text;
using EnergyManagementApi.Authorization;
using EnergyManagementApi.Business.Concrete;
using EnergyManagementApi.Business.Interfaces;
using EnergyManagementApi.Business.Strategies.Forecasting;
using EnergyManagementApi.Business.Strategies.Recommendations;
using EnergyManagementApi.Business.Strategies.Simulation;
using EnergyManagementApi.Business.Validation.Auth;
using EnergyManagementApi.Common.Settings;
using EnergyManagementApi.Data;
using EnergyManagementApi.DataAccess.Concrete;
using EnergyManagementApi.DataAccess.Interfaces;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace EnergyManagementApi.Extensions
{
    /// <summary>
    /// All dependency injection registrations live here so Program.cs stays a thin composition root.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        public const string FrontendCorsPolicy = "AllowFrontend";

        public static IServiceCollection AddSettings(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<DatabaseSettings>(configuration.GetSection("Settings"));
            services.Configure<TokenOptions>(configuration.GetSection("TokenOptions"));
            services.Configure<SmtpOptions>(configuration.GetSection("SmtpOptions"));
            services.Configure<OpenMeteoOptions>(configuration.GetSection("OpenMeteoOptions"));
            services.Configure<AppUrlOptions>(configuration.GetSection("AppUrlOptions"));
            services.Configure<PasswordResetOptions>(configuration.GetSection("PasswordResetOptions"));
            services.Configure<AdminSeedOptions>(configuration.GetSection("AdminSeed"));
            return services;
        }

        public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetSection("Settings:ConnectionString").Value
                ?? throw new InvalidOperationException("Settings:ConnectionString is not configured.");

            services.AddDbContext<EnergyManagementContext>(options =>
                options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36)),
                    mySql => mySql.MigrationsAssembly(typeof(EnergyManagementContext).Assembly.FullName)));

            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IEnergyReadingRepository, EnergyReadingRepository>();
            return services;
        }

        public static IServiceCollection AddBusinessServices(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

            // Infrastructure
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            services.AddSingleton<ITokenService, JwtTokenService>();
            services.AddScoped<IEmailService, SmtpEmailService>();

            // Auth and users
            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAdminAccountSeeder, AdminAccountSeeder>();

            // House, floor plan, outlets and appliances
            services.AddScoped<IHouseAccessService, HouseAccessService>();
            services.AddScoped<IHouseService, HouseService>();
            services.AddScoped<IRoomService, RoomService>();
            services.AddScoped<IOutletService, OutletService>();
            services.AddScoped<IDeviceService, DeviceService>();
            services.AddScoped<ICatalogueService, CatalogueService>();
            services.AddScoped<ITariffService, TariffService>();

            // Users, roles and profile
            services.AddScoped<IAdminLockoutGuard, AdminLockoutGuard>();
            services.AddScoped<IUserAccessService, UserAccessService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IProfileService, ProfileService>();

            // Simulation: one strategy per scenario, picked by the factory
            services.AddSingleton<IScenarioProfile, NormalScenarioProfile>();
            services.AddSingleton<IScenarioProfile, WinterScenarioProfile>();
            services.AddSingleton<IScenarioProfile, SummerScenarioProfile>();
            services.AddSingleton<IScenarioProfile, HolidayScenarioProfile>();
            services.AddSingleton<IScenarioProfile, SavingScenarioProfile>();
            services.AddSingleton<IScenarioProfileFactory, ScenarioProfileFactory>();
            services.AddSingleton<IConsumptionSimulator, ConsumptionSimulator>();
            services.AddScoped<ITemperatureProvider, TemperatureProvider>();
            services.AddScoped<ISimulationService, SimulationService>();

            // Consumption views
            services.AddScoped<IConsumptionSourceService, ConsumptionSourceService>();
            services.AddScoped<IDashboardService, DashboardService>();
            services.AddScoped<IHeatMapService, HeatMapService>();
            services.AddScoped<IComparisonService, ComparisonService>();

            // Forecast: one strategy per method, chosen by how much data there is
            services.AddSingleton<IConsumptionForecaster, LinearRegressionForecaster>();
            services.AddSingleton<IConsumptionForecaster, MovingAverageForecaster>();
            services.AddSingleton<IForecasterSelector, ForecasterSelector>();
            services.AddScoped<IForecastService, ForecastService>();

            // Recommendations: every registered rule runs
            services.AddSingleton<IRecommendationRule, TimeShiftingRule>();
            services.AddSingleton<IRecommendationRule, TariffChangeRule>();
            services.AddSingleton<IRecommendationRule, StandbyRule>();
            services.AddSingleton<IRecommendationRule, ApplianceReplacementRule>();
            services.AddScoped<IUsageProfileService, UsageProfileService>();
            services.AddScoped<IRecommendationService, RecommendationService>();
            services.AddScoped<IWhatIfService, WhatIfService>();
            services.AddScoped<IAlertService, AlertService>();
            services.AddScoped<IGoalService, GoalService>();
            services.AddScoped<IDetectionService, DetectionService>();
            services.AddSingleton<IReportPdfRenderer, QuestPdfReportRenderer>();
            services.AddScoped<IReportService, ReportService>();
            services.AddScoped<IOverviewService, OverviewService>();
            services.AddHttpClient<IOpenMeteoClient, OpenMeteoClient>((provider, client) =>
                client.Timeout = TimeSpan.FromSeconds(provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpenMeteoOptions>>().Value.TimeoutSeconds));
            return services;
        }

        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var tokenOptions = configuration.GetSection("TokenOptions").Get<TokenOptions>() ?? new TokenOptions();
            if (Encoding.UTF8.GetByteCount(tokenOptions.SecurityKey) < 32)
            {
                throw new InvalidOperationException("TokenOptions:SecurityKey must be at least 32 bytes. Set it with dotnet user-secrets.");
            }

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = tokenOptions.Issuer,
                    ValidAudience = tokenOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(tokenOptions.SecurityKey)),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = TokenValidatedHandler.OnTokenValidatedAsync
                };
            });

            services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
            services.AddAuthorization();
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, HttpCurrentUserService>();
            return services;
        }

        public static IServiceCollection AddSwaggerWithBearer(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "EnergyManagementApi", Version = "v1" });
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Paste the access token returned by /api/Auth/Login."
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
                        Array.Empty<string>()
                    }
                });
            });
            return services;
        }

        public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
            services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
            return services;
        }
    }
}
