extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MimeKit;
using StepWise.Configuration.Options;
using StepWise.Services.Mail;
using AppHostProgram = AppHost::Program;

namespace StepWise.Server.Test;

[CollectionDefinition(Name)]
public class ServerIntegrationCollection : ICollectionFixture<ServerIntegrationFixture>
{
    public const string Name = "Server integration";
}

public class ServerIntegrationFixture : IAsyncLifetime
{
    private AspirePostgres? _database;
    private CustomWebApplicationFactory<Program>? _factory;

    public CustomWebApplicationFactory<Program> Factory =>
        _factory ?? throw new InvalidOperationException("The integration fixture has not started.");

    public string ConnectionString =>
        _database?.ConnectionString ?? throw new InvalidOperationException("The integration fixture has not started.");

    public async Task InitializeAsync()
    {
        try
        {
            _database = await AspirePostgres.StartAsync();
            _factory = new(_database.ConnectionString);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}

public class AspirePostgres : IAsyncDisposable
{
    private const string Username = "postgres";
    private readonly IDistributedApplicationTestingBuilder _builder;

    private AspirePostgres(IDistributedApplicationTestingBuilder builder, string connectionString)
    {
        _builder = builder;
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public static async Task<AspirePostgres> StartAsync(CancellationToken cancellationToken = default)
    {
        var passwordValue = $"test-{Guid.NewGuid():N}";
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(
            [
                "DcpPublisher:RandomizePorts=true",
                $"Parameters:pgusername={Username}",
                $"Parameters:pgpassword={passwordValue}",
            ],
            cancellationToken);

        try
        {
            builder.Resources.Clear();
            var username = builder.AddParameter("test-pgusername", Username);
            var password = builder.AddParameter("test-pgpassword", passwordValue, secret: true);
            builder.AddPostgres("test-postgres", username, password)
                .WithImage("postgres:18")
                .WithContainerRuntimeArgs("--tmpfs", "/var/lib/postgresql")
                .AddDatabase("test-stepwise", databaseName: "stepwise");

            var application = await builder.BuildAsync(cancellationToken);
            await application.StartAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(2));
            await application.ResourceNotifications.WaitForResourceHealthyAsync("test-postgres", timeout.Token);

            var connectionString = await application.GetConnectionStringAsync("test-stepwise", cancellationToken)
                ?? throw new InvalidOperationException("Aspire did not provide the PostgreSQL connection string.");

            return new(builder, connectionString);
        }
        catch
        {
            await builder.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => _builder.DisposeAsync();
}

public class CustomWebApplicationFactory<TProgram>
    (string connectionString, string environment = "Test") : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.PostConfigure<AuthOptions>(options => options.AllowRegistration = true);
            services.RemoveAll<IMailService>();
            services.AddSingleton<IMailService>(new TestMailService());
        });
    }

    private class TestMailService : IMailService
    {
        public Task<bool> Send(MimeMessage mail, CancellationToken ct) => Task.FromResult(true);
    }
}
