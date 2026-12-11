using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EnergyManagementApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "device_categories",
                columns: table => new
                {
                    category_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    category_name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    description = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_categories", x => x.category_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    permission_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    permission_key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    description = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.permission_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    role_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    role_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.role_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "tariffs",
                columns: table => new
                {
                    tariff_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    tariff_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    description = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tariffs", x => x.tariff_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "weather_data",
                columns: table => new
                {
                    weather_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    city = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    record_date = table.Column<DateOnly>(type: "date", nullable: false),
                    avg_temp_c = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    min_temp_c = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    max_temp_c = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_weather_data", x => x.weather_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "device_templates",
                columns: table => new
                {
                    template_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    category_id = table.Column<int>(type: "int", nullable: false),
                    template_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rated_power_w = table.Column<int>(type: "int", nullable: false),
                    min_power_w = table.Column<int>(type: "int", nullable: false),
                    max_power_w = table.Column<int>(type: "int", nullable: false),
                    standby_power_w = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    avg_daily_hours = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    is_shiftable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_portable = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_templates", x => x.template_id);
                    table.ForeignKey(
                        name: "FK_device_templates_device_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "device_categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    role_id = table.Column<int>(type: "int", nullable: false),
                    permission_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "FK_role_permissions_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "permission_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "role_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    full_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    email = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    password_hash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    phone = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    email_notifications = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)"),
                    last_login = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.user_id);
                    table.ForeignKey(
                        name: "FK_users_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "role_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "tariff_rates",
                columns: table => new
                {
                    rate_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    tariff_id = table.Column<int>(type: "int", nullable: false),
                    period_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    start_hour = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    end_hour = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    price_per_kwh = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tariff_rates", x => x.rate_id);
                    table.ForeignKey(
                        name: "FK_tariff_rates_tariffs_tariff_id",
                        column: x => x.tariff_id,
                        principalTable: "tariffs",
                        principalColumn: "tariff_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "houses",
                columns: table => new
                {
                    house_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    tariff_id = table.Column<int>(type: "int", nullable: false),
                    house_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    city = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    address = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    area_m2 = table.Column<decimal>(type: "decimal(7,2)", precision: 7, scale: 2, nullable: false),
                    resident_count = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    house_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    heating_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_houses", x => x.house_id);
                    table.ForeignKey(
                        name: "FK_houses_tariffs_tariff_id",
                        column: x => x.tariff_id,
                        principalTable: "tariffs",
                        principalColumn: "tariff_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_houses_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "password_resets",
                columns: table => new
                {
                    reset_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    token_hash = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    used_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_password_resets", x => x.reset_id);
                    table.ForeignKey(
                        name: "FK_password_resets_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "consumption_goals",
                columns: table => new
                {
                    goal_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    goal_month = table.Column<DateOnly>(type: "date", nullable: false),
                    target_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    target_cost_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    alert_at_80 = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    alert_on_exceed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    alert_unidentified = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consumption_goals", x => x.goal_id);
                    table.ForeignKey(
                        name: "FK_consumption_goals_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "devices",
                columns: table => new
                {
                    device_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    category_id = table.Column<int>(type: "int", nullable: false),
                    template_id = table.Column<int>(type: "int", nullable: true),
                    device_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    brand = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    energy_class = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rated_power_w = table.Column<int>(type: "int", nullable: false),
                    standby_power_w = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    avg_daily_hours = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    is_shiftable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_portable = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_devices", x => x.device_id);
                    table.ForeignKey(
                        name: "FK_devices_device_categories_category_id",
                        column: x => x.category_id,
                        principalTable: "device_categories",
                        principalColumn: "category_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_devices_device_templates_template_id",
                        column: x => x.template_id,
                        principalTable: "device_templates",
                        principalColumn: "template_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_devices_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "forecasts",
                columns: table => new
                {
                    forecast_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    forecast_date = table.Column<DateOnly>(type: "date", nullable: false),
                    predicted_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    predicted_cost_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    actual_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    method = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forecasts", x => x.forecast_id);
                    table.ForeignKey(
                        name: "FK_forecasts_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "rooms",
                columns: table => new
                {
                    room_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    room_name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    room_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    floor_no = table.Column<byte>(type: "tinyint unsigned", nullable: false),
                    pos_x = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    pos_y = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    width = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    height = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rooms", x => x.room_id);
                    table.ForeignKey(
                        name: "FK_rooms_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "simulations",
                columns: table => new
                {
                    simulation_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    scenario = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_simulations", x => x.simulation_id);
                    table.ForeignKey(
                        name: "FK_simulations_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_simulations_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "outlets",
                columns: table => new
                {
                    outlet_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    room_id = table.Column<int>(type: "int", nullable: false),
                    outlet_name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    outlet_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outlets", x => x.outlet_id);
                    table.ForeignKey(
                        name: "FK_outlets_rooms_room_id",
                        column: x => x.room_id,
                        principalTable: "rooms",
                        principalColumn: "room_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "whatif_scenarios",
                columns: table => new
                {
                    scenario_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    base_simulation_id = table.Column<int>(type: "int", nullable: false),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    scenario_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    baseline_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    baseline_cost_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    result_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    result_cost_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    is_saved = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatif_scenarios", x => x.scenario_id);
                    table.ForeignKey(
                        name: "FK_whatif_scenarios_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_whatif_scenarios_simulations_base_simulation_id",
                        column: x => x.base_simulation_id,
                        principalTable: "simulations",
                        principalColumn: "simulation_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_whatif_scenarios_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "alerts",
                columns: table => new
                {
                    alert_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    outlet_id = table.Column<int>(type: "int", nullable: true),
                    alert_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    message = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_read = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    email_sent = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alerts", x => x.alert_id);
                    table.ForeignKey(
                        name: "FK_alerts_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_alerts_outlets_outlet_id",
                        column: x => x.outlet_id,
                        principalTable: "outlets",
                        principalColumn: "outlet_id",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "energy_readings",
                columns: table => new
                {
                    reading_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    simulation_id = table.Column<int>(type: "int", nullable: false),
                    outlet_id = table.Column<int>(type: "int", nullable: false),
                    device_id = table.Column<int>(type: "int", nullable: true),
                    reading_time = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    active_kwh = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    standby_kwh = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    total_kwh = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    avg_power_w = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    cost_tl = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_energy_readings", x => x.reading_id);
                    table.ForeignKey(
                        name: "FK_energy_readings_devices_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "device_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_energy_readings_outlets_outlet_id",
                        column: x => x.outlet_id,
                        principalTable: "outlets",
                        principalColumn: "outlet_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_energy_readings_simulations_simulation_id",
                        column: x => x.simulation_id,
                        principalTable: "simulations",
                        principalColumn: "simulation_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "outlet_connections",
                columns: table => new
                {
                    connection_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    outlet_id = table.Column<int>(type: "int", nullable: false),
                    device_id = table.Column<int>(type: "int", nullable: false),
                    plugged_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    unplugged_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    detection = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    confidence = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    is_confirmed = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outlet_connections", x => x.connection_id);
                    table.ForeignKey(
                        name: "FK_outlet_connections_devices_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "device_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_outlet_connections_outlets_outlet_id",
                        column: x => x.outlet_id,
                        principalTable: "outlets",
                        principalColumn: "outlet_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "recommendations",
                columns: table => new
                {
                    recommendation_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    house_id = table.Column<int>(type: "int", nullable: false),
                    device_id = table.Column<int>(type: "int", nullable: true),
                    outlet_id = table.Column<int>(type: "int", nullable: true),
                    rec_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    message = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    est_saving_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    est_saving_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP(6)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recommendations", x => x.recommendation_id);
                    table.ForeignKey(
                        name: "FK_recommendations_devices_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "device_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_recommendations_houses_house_id",
                        column: x => x.house_id,
                        principalTable: "houses",
                        principalColumn: "house_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_recommendations_outlets_outlet_id",
                        column: x => x.outlet_id,
                        principalTable: "outlets",
                        principalColumn: "outlet_id",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "whatif_actions",
                columns: table => new
                {
                    action_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    scenario_id = table.Column<int>(type: "int", nullable: false),
                    action_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    device_id = table.Column<int>(type: "int", nullable: true),
                    new_start_hour = table.Column<byte>(type: "tinyint unsigned", nullable: true),
                    hours_reduced = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: true),
                    new_template_id = table.Column<int>(type: "int", nullable: true),
                    new_tariff_id = table.Column<int>(type: "int", nullable: true),
                    saving_kwh = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    saving_tl = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_whatif_actions", x => x.action_id);
                    table.ForeignKey(
                        name: "FK_whatif_actions_device_templates_new_template_id",
                        column: x => x.new_template_id,
                        principalTable: "device_templates",
                        principalColumn: "template_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_whatif_actions_devices_device_id",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "device_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_whatif_actions_tariffs_new_tariff_id",
                        column: x => x.new_tariff_id,
                        principalTable: "tariffs",
                        principalColumn: "tariff_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_whatif_actions_whatif_scenarios_scenario_id",
                        column: x => x.scenario_id,
                        principalTable: "whatif_scenarios",
                        principalColumn: "scenario_id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "device_categories",
                columns: new[] { "category_id", "category_name", "description" },
                values: new object[,]
                {
                    { 1, "Refrigeration", "Fridges and freezers" },
                    { 2, "Laundry", "Washing, drying and ironing" },
                    { 3, "Kitchen", "Cooking and small kitchen appliances" },
                    { 4, "Climate", "Heating, cooling and water heating" },
                    { 5, "Lighting", "Lighting circuits" },
                    { 6, "Entertainment", "TV and gaming" },
                    { 7, "Computing", "Computers, network devices and chargers" },
                    { 8, "Personal care", "Hair dryers and similar" },
                    { 9, "Cleaning", "Vacuum cleaners and similar" }
                });

            migrationBuilder.InsertData(
                table: "permissions",
                columns: new[] { "permission_id", "description", "permission_key" },
                values: new object[,]
                {
                    { 1, "View and update own profile", "profile.manage" },
                    { 2, "View the admin system overview", "system.overview" },
                    { 3, "List, add, activate and deactivate users", "users.manage" },
                    { 4, "Edit role permissions", "roles.manage" },
                    { 5, "Manage device categories and templates", "catalogue.manage" },
                    { 6, "View any house read-only for support", "houses.view_all" },
                    { 7, "Add, edit and delete own houses", "houses.manage" },
                    { 8, "Draw rooms on the floor plan", "floorplan.manage" },
                    { 9, "Manage outlets", "outlets.manage" },
                    { 10, "Manage appliances and outlet connections", "devices.manage" },
                    { 11, "Run consumption simulations", "simulations.run" },
                    { 12, "View the dashboard", "dashboard.view" },
                    { 13, "View the floor plan heat map", "heatmap.view" },
                    { 14, "Compare this month with last month", "comparison.view" },
                    { 15, "View the consumption forecast", "forecast.view" },
                    { 16, "View, apply and reject recommendations", "recommendations.manage" },
                    { 17, "Use the What If? simulator", "whatif.use" },
                    { 18, "Set goals and manage alerts", "goals.manage" },
                    { 19, "Create and print reports", "reports.view" }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "role_id", "role_name" },
                values: new object[,]
                {
                    { 1, "Admin" },
                    { 2, "Homeowner" }
                });

            migrationBuilder.InsertData(
                table: "tariffs",
                columns: new[] { "tariff_id", "description", "tariff_name" },
                values: new object[,]
                {
                    { 1, "Same price for every hour of the day", "Single-rate" },
                    { 2, "Day, peak and night prices", "Three-rate" }
                });

            migrationBuilder.InsertData(
                table: "device_templates",
                columns: new[] { "template_id", "avg_daily_hours", "category_id", "is_portable", "is_shiftable", "max_power_w", "min_power_w", "rated_power_w", "standby_power_w", "template_name" },
                values: new object[,]
                {
                    { 1, 8.0m, 1, false, false, 250, 80, 150, 1.0m, "Refrigerator" },
                    { 2, 9.0m, 1, false, false, 200, 70, 120, 1.0m, "Deep freezer" },
                    { 3, 1.0m, 2, false, true, 2400, 400, 2000, 1.0m, "Washing machine" },
                    { 4, 0.7m, 2, false, true, 3000, 1800, 2500, 1.0m, "Tumble dryer" },
                    { 5, 0.3m, 2, true, false, 2600, 1800, 2200, 0.0m, "Iron" },
                    { 6, 1.2m, 3, false, true, 2200, 1200, 1800, 1.0m, "Dishwasher" },
                    { 7, 0.8m, 3, false, false, 3000, 2000, 2400, 2.0m, "Oven" },
                    { 8, 0.3m, 3, true, false, 1300, 700, 1000, 2.0m, "Microwave" },
                    { 9, 0.3m, 3, true, false, 2400, 1800, 2000, 0.0m, "Electric kettle" },
                    { 10, 0.2m, 3, true, false, 1200, 700, 900, 0.0m, "Toaster" },
                    { 11, 4.0m, 4, false, false, 2500, 800, 1200, 3.0m, "Air conditioner" },
                    { 12, 4.0m, 4, true, false, 2500, 1000, 2000, 0.0m, "Electric heater" },
                    { 13, 2.0m, 4, false, true, 3000, 1500, 2000, 0.0m, "Electric water heater" },
                    { 14, 6.0m, 5, false, false, 200, 10, 60, 0.0m, "LED lighting circuit" },
                    { 15, 5.0m, 6, false, false, 250, 60, 120, 1.0m, "Television" },
                    { 16, 2.0m, 6, true, false, 220, 80, 150, 2.0m, "Game console" },
                    { 17, 5.0m, 7, false, false, 400, 80, 200, 3.0m, "Desktop computer" },
                    { 18, 6.0m, 7, true, false, 100, 30, 60, 1.0m, "Laptop" },
                    { 19, 24.0m, 7, false, false, 20, 6, 12, 0.0m, "Router / modem" },
                    { 20, 3.0m, 7, true, false, 25, 5, 10, 0.3m, "Phone charger" },
                    { 21, 0.2m, 8, true, false, 2200, 1200, 1800, 0.0m, "Hair dryer" },
                    { 22, 0.3m, 9, true, false, 2000, 700, 1400, 0.0m, "Vacuum cleaner" }
                });

            migrationBuilder.InsertData(
                table: "role_permissions",
                columns: new[] { "permission_id", "role_id" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 2, 1 },
                    { 3, 1 },
                    { 4, 1 },
                    { 5, 1 },
                    { 6, 1 },
                    { 1, 2 },
                    { 7, 2 },
                    { 8, 2 },
                    { 9, 2 },
                    { 10, 2 },
                    { 11, 2 },
                    { 12, 2 },
                    { 13, 2 },
                    { 14, 2 },
                    { 15, 2 },
                    { 16, 2 },
                    { 17, 2 },
                    { 18, 2 },
                    { 19, 2 }
                });

            migrationBuilder.InsertData(
                table: "tariff_rates",
                columns: new[] { "rate_id", "end_hour", "period_name", "price_per_kwh", "start_hour", "tariff_id" },
                values: new object[,]
                {
                    { 1, (byte)24, "All day", 2.6000m, (byte)0, 1 },
                    { 2, (byte)17, "Day", 2.5500m, (byte)6, 2 },
                    { 3, (byte)22, "Peak", 3.9000m, (byte)17, 2 },
                    { 4, (byte)6, "Night", 1.5500m, (byte)22, 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_alerts_house_id_is_read",
                table: "alerts",
                columns: new[] { "house_id", "is_read" });

            migrationBuilder.CreateIndex(
                name: "IX_alerts_outlet_id",
                table: "alerts",
                column: "outlet_id");

            migrationBuilder.CreateIndex(
                name: "IX_consumption_goals_house_id_goal_month",
                table: "consumption_goals",
                columns: new[] { "house_id", "goal_month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_device_templates_category_id",
                table: "device_templates",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_devices_category_id",
                table: "devices",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "IX_devices_house_id",
                table: "devices",
                column: "house_id");

            migrationBuilder.CreateIndex(
                name: "IX_devices_template_id",
                table: "devices",
                column: "template_id");

            migrationBuilder.CreateIndex(
                name: "IX_energy_readings_device_id",
                table: "energy_readings",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "IX_energy_readings_outlet_id_reading_time",
                table: "energy_readings",
                columns: new[] { "outlet_id", "reading_time" });

            migrationBuilder.CreateIndex(
                name: "IX_energy_readings_simulation_id_reading_time",
                table: "energy_readings",
                columns: new[] { "simulation_id", "reading_time" });

            migrationBuilder.CreateIndex(
                name: "IX_forecasts_house_id_forecast_date",
                table: "forecasts",
                columns: new[] { "house_id", "forecast_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_houses_tariff_id",
                table: "houses",
                column: "tariff_id");

            migrationBuilder.CreateIndex(
                name: "IX_houses_user_id",
                table: "houses",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_outlet_connections_device_id",
                table: "outlet_connections",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "IX_outlet_connections_outlet_id_unplugged_at",
                table: "outlet_connections",
                columns: new[] { "outlet_id", "unplugged_at" });

            migrationBuilder.CreateIndex(
                name: "IX_outlets_room_id",
                table: "outlets",
                column: "room_id");

            migrationBuilder.CreateIndex(
                name: "IX_password_resets_token_hash",
                table: "password_resets",
                column: "token_hash");

            migrationBuilder.CreateIndex(
                name: "IX_password_resets_user_id",
                table: "password_resets",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_permissions_permission_key",
                table: "permissions",
                column: "permission_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_recommendations_device_id",
                table: "recommendations",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "IX_recommendations_house_id",
                table: "recommendations",
                column: "house_id");

            migrationBuilder.CreateIndex(
                name: "IX_recommendations_outlet_id",
                table: "recommendations",
                column: "outlet_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_permission_id",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "IX_roles_role_name",
                table: "roles",
                column: "role_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_rooms_house_id",
                table: "rooms",
                column: "house_id");

            migrationBuilder.CreateIndex(
                name: "IX_simulations_created_by",
                table: "simulations",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_simulations_house_id",
                table: "simulations",
                column: "house_id");

            migrationBuilder.CreateIndex(
                name: "IX_tariff_rates_tariff_id",
                table: "tariff_rates",
                column: "tariff_id");

            migrationBuilder.CreateIndex(
                name: "IX_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_role_id",
                table: "users",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_weather_data_city_record_date",
                table: "weather_data",
                columns: new[] { "city", "record_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_whatif_actions_device_id",
                table: "whatif_actions",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_actions_new_tariff_id",
                table: "whatif_actions",
                column: "new_tariff_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_actions_new_template_id",
                table: "whatif_actions",
                column: "new_template_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_actions_scenario_id",
                table: "whatif_actions",
                column: "scenario_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_scenarios_base_simulation_id",
                table: "whatif_scenarios",
                column: "base_simulation_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_scenarios_house_id",
                table: "whatif_scenarios",
                column: "house_id");

            migrationBuilder.CreateIndex(
                name: "IX_whatif_scenarios_user_id",
                table: "whatif_scenarios",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alerts");

            migrationBuilder.DropTable(
                name: "consumption_goals");

            migrationBuilder.DropTable(
                name: "energy_readings");

            migrationBuilder.DropTable(
                name: "forecasts");

            migrationBuilder.DropTable(
                name: "outlet_connections");

            migrationBuilder.DropTable(
                name: "password_resets");

            migrationBuilder.DropTable(
                name: "recommendations");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "tariff_rates");

            migrationBuilder.DropTable(
                name: "weather_data");

            migrationBuilder.DropTable(
                name: "whatif_actions");

            migrationBuilder.DropTable(
                name: "outlets");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "devices");

            migrationBuilder.DropTable(
                name: "whatif_scenarios");

            migrationBuilder.DropTable(
                name: "rooms");

            migrationBuilder.DropTable(
                name: "device_templates");

            migrationBuilder.DropTable(
                name: "simulations");

            migrationBuilder.DropTable(
                name: "device_categories");

            migrationBuilder.DropTable(
                name: "houses");

            migrationBuilder.DropTable(
                name: "tariffs");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "roles");
        }
    }
}
