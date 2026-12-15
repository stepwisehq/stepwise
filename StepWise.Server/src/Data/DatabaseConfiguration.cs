using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using StepWise.Configuration.Options;
using StepWise.Data.Interceptors;
using StepWise.Data.Models;
using StepWise.Server.Data.Extensions;

namespace StepWise.Data;

public static partial class DatabaseConfiguration {
    public static IServiceCollection AddStepWiseDatabase(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment) {
        var dataOptions = new StepWiseDataOptions();
        configuration.GetSection("Data").Bind(dataOptions);
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var connStringBuilder = new NpgsqlConnectionStringBuilder(connectionString);
        if (dataOptions.DbHost is not null) connStringBuilder.Host = dataOptions.DbHost;
        if (dataOptions.DbUsername is not null) connStringBuilder.Username = dataOptions.DbUsername;
        if (dataOptions.DbPassword is not null) connStringBuilder.Password = dataOptions.DbPassword;

        services.AddDbContextPool<StepWiseDbContext>(options =>
            options
            .AddInterceptors(new SelectForUpdateCommandInterceptor())
            .UseNpgsql(connStringBuilder.ToString(), options =>
                options
                    .MapStepWiseEnums()
                    .UseVector()
                    .MigrationsHistoryTable("__ef_migrations_history"))
            );
        if (environment.IsDevelopment()) {
            LinqToDB.Data.DataConnection.TurnTraceSwitchOn();
            LinqToDB.Data.DataConnection.WriteTraceLine = (message, displayName, level) => { Console.WriteLine($"{message} {displayName}"); };
        }
        return services;
    }

    public static async Task InitializeDatabaseAsync(this WebApplication app) {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<StepWiseOptions>>().Value.Data;
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("StepWise.Data.Startup");

        if (options.AutoMigrate) {
            if ((await db.Database.GetPendingMigrationsAsync()).Any()) {
                MigratingDatabase(logger);
                await db.Database.MigrateAsync();
                var connection = (NpgsqlConnection)db.Database.GetDbConnection();
                if (connection.State == System.Data.ConnectionState.Closed) await connection.OpenAsync();
                // Newly created PostgreSQL enums and extensions must be visible on this connection.
                await connection.ReloadTypesAsync();
            }
        }

        await DatabaseInitializer.FirstRun(db, scope.ServiceProvider.GetRequiredService<StepWise.Services.OrganizationService>());

        WarmingDatabase(logger);
        await db.Database.OpenConnectionAsync();
        await db.Database.CloseConnectionAsync();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Migrating database")]
    private static partial void MigratingDatabase(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Warming database")]
    private static partial void WarmingDatabase(ILogger logger);
}
