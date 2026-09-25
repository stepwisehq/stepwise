extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using MimeKit;
using StepWise.Configuration.Options;
using StepWise.Search;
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

[CollectionDefinition(Name)]
public class SemanticIntegrationCollection : ICollectionFixture<SemanticIntegrationFixture>
{
    public const string Name = "Semantic integration";
}

public class SemanticIntegrationFixture : IAsyncLifetime
{
    private AspirePostgres? _database;
    private SemanticAspireOllama? _ollama;
    private SemanticWebApplicationFactory? _factory;

    public SemanticWebApplicationFactory Factory =>
        _factory ?? throw new InvalidOperationException("The semantic integration fixture has not started.");

    public async Task InitializeAsync()
    {
        try
        {
            _database = await AspirePostgres.StartAsync();
            _ollama = await SemanticAspireOllama.StartAsync();
            _factory = new(_database.ConnectionString, _ollama.ConnectionString);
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

        if (_ollama is not null)
        {
            await _ollama.DisposeAsync();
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
                .WithImage("pgvector/pgvector:0.8.1-pg18-trixie")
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
            try
            {
                await builder.DisposeAsync();
            }
            catch
            {
            }
            throw;
        }
    }

    public ValueTask DisposeAsync() => _builder.DisposeAsync();
}

public class SemanticAspireOllama : IAsyncDisposable
{
    private readonly IDistributedApplicationTestingBuilder _builder;

    private SemanticAspireOllama(IDistributedApplicationTestingBuilder builder, string connectionString)
    {
        _builder = builder;
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public static async Task<SemanticAspireOllama> StartAsync(CancellationToken cancellationToken = default)
    {
        const string modelResourceName = "semantic-test-embeddings";
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<AppHostProgram>(
            [
                "DcpPublisher:RandomizePorts=true",
                "Parameters:pgusername=postgres",
                $"Parameters:pgpassword=test-{Guid.NewGuid():N}",
            ],
            cancellationToken);

        try
        {
            builder.Resources.Clear();
            var ollama = builder.AddOllama("test-ollama")
                .WithDataVolume("stepwise-test-ollama-models");
            ollama.AddModel(
                modelResourceName,
                SemanticEmbeddingProvider.NomicModel);

            var application = await builder.BuildAsync(cancellationToken);
            await application.StartAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            await application.ResourceNotifications.WaitForResourceHealthyAsync(
                modelResourceName,
                timeout.Token);

            var connectionString = await application.GetConnectionStringAsync(
                modelResourceName,
                cancellationToken)
                ?? throw new InvalidOperationException("Aspire did not provide the Ollama connection string.");

            return new(builder, connectionString);
        }
        catch
        {
            try
            {
                await builder.DisposeAsync();
            }
            catch
            {
            }
            throw;
        }
    }

    public ValueTask DisposeAsync() => _builder.DisposeAsync();
}

public class CustomWebApplicationFactory<TProgram>
    (
        string connectionString,
        string environment = "Test",
        string embeddingConnectionString = "Endpoint=http://127.0.0.1:1;Model=nomic-embed-text:v1.5")
    : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("ConnectionStrings:feature-embeddings", embeddingConnectionString);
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

public class SemanticWebApplicationFactory(
    string connectionString,
    string embeddingConnectionString)
    : CustomWebApplicationFactory<Program>(
        connectionString,
        embeddingConnectionString: embeddingConnectionString)
{
    public SemanticEmbeddingFailureState EmbeddingFailure { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<AuthOptions>(options => options.AutoCreateUserOrg = true);
            services.Configure<HttpClientFactoryOptions>(
                SemanticEmbeddingClient.HttpClientName,
                options => options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                    httpBuilder.AdditionalHandlers.Add(new SemanticEmbeddingFailureHandler(EmbeddingFailure))));
        });
    }
}

public class SemanticEmbeddingFailureState
{
    public bool Enabled { get; set; }
    public TimeSpan Delay { get; set; }
    public Task RequestStarted => _requestStarted.Task;
    public Task CancellationObserved => _cancellationObserved.Task;

    private TaskCompletionSource _requestStarted = CreateSignal();
    private TaskCompletionSource _cancellationObserved = CreateSignal();

    public void ResetObservations()
    {
        Interlocked.Exchange(ref _requestStarted, CreateSignal());
        Interlocked.Exchange(ref _cancellationObserved, CreateSignal());
    }

    public void ObserveRequest() => _requestStarted.TrySetResult();

    public void ObserveCancellation() => _cancellationObserved.TrySetResult();

    private static TaskCompletionSource CreateSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public class SemanticEmbeddingFailureHandler(SemanticEmbeddingFailureState state) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        state.ObserveRequest();
        try
        {
            if (state.Delay > TimeSpan.Zero)
            {
                await Task.Delay(state.Delay, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            state.ObserveCancellation();
            throw;
        }

        return state.Enabled
            ? new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)
            : await base.SendAsync(request, cancellationToken);
    }
}
