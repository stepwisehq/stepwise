extern alias AppHost;

using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using MimeKit;
using StepWise.Configuration.Options;
using StepWise.Search;
using StepWise.Services.Mail;
using AppHostProgram = AppHost::Program;
using TeiEmbeddingResource = AppHost::StepWise.AppHost.TeiEmbeddingResource;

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
    private AuthorizationTestContext? _authorization;

    public CustomWebApplicationFactory<Program> Factory =>
        _factory ?? throw new InvalidOperationException("The integration fixture has not started.");

    public string ConnectionString =>
        _database?.ConnectionString ?? throw new InvalidOperationException("The integration fixture has not started.");

    public AuthorizationTestContext Authorization =>
        _authorization ?? throw new InvalidOperationException("The authorization test context has not started.");

    public async Task InitializeAsync()
    {
        try
        {
            _database = await AspirePostgres.StartAsync();
            _factory = new(_database.ConnectionString);
            _authorization = await AuthorizationTestContext.CreateAsync(_factory);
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
    private SemanticAspireTei? _tei;
    private SemanticWebApplicationFactory? _factory;

    public SemanticWebApplicationFactory Factory =>
        _factory ?? throw new InvalidOperationException("The semantic integration fixture has not started.");

    public string ConnectionString =>
        _database?.ConnectionString ?? throw new InvalidOperationException("The semantic integration fixture has not started.");

    public async Task InitializeAsync()
    {
        try
        {
            _database = await AspirePostgres.StartAsync();
            _tei = await SemanticAspireTei.StartAsync();
            _factory = new(_database.ConnectionString, _tei.ConnectionString);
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

        if (_tei is not null)
        {
            await _tei.DisposeAsync();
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

public class SemanticAspireTei : IAsyncDisposable
{
    private readonly IDistributedApplicationTestingBuilder _builder;

    private SemanticAspireTei(IDistributedApplicationTestingBuilder builder, string connectionString)
    {
        _builder = builder;
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public static async Task<SemanticAspireTei> StartAsync(CancellationToken cancellationToken = default)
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
            TeiEmbeddingResource.AddTeiEmbedding(
                builder,
                modelResourceName,
                "stepwise-test-tei-models");

            var application = await builder.BuildAsync(cancellationToken);
            await application.StartAsync(cancellationToken);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromMinutes(10));
            await application.ResourceNotifications.WaitForResourceHealthyAsync(
                modelResourceName,
                timeout.Token);

            var endpoint = application.GetEndpoint(modelResourceName, "http");
            var connectionString = $"Endpoint={new Uri(endpoint, "/v1")};Model={TeiEmbeddingResource.ModelId}";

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
        string? embeddingConnectionString = null)
    : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Search:SemanticEnabled", (embeddingConnectionString is not null).ToString());
        if (embeddingConnectionString is not null)
            builder.UseSetting("ConnectionStrings:feature-embeddings", embeddingConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.PostConfigure<AuthOptions>(options => options.AllowRegistration = true);
            services.RemoveAll<IMailService>();
            services.AddSingleton<IMailService>(new TestMailService());
            services.AddAuthorizationTestAuthentication();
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
            // Near-limit embeddings need more inference time on shared CPU-only CI runners.
            services.PostConfigureAll<HttpStandardResilienceOptions>(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromMinutes(1);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(2);
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(2);
            });
            services.Configure<HttpClientFactoryOptions>(
                OpenAiEmbeddingClient.HttpClientName,
                options => options.HttpMessageHandlerBuilderActions.Add(httpBuilder =>
                    httpBuilder.AdditionalHandlers.Add(new SemanticEmbeddingFailureHandler(EmbeddingFailure))));
        });
    }
}

public class SemanticEmbeddingFailureState
{
    public bool Enabled { get; set; }
    public string? ResponseBody { get; set; }
    public int? FailAfterRequests { get; set; }
    public TimeSpan Delay { get; set; }
    public int RequestCount => _requestCount;
    public Task RequestStarted => _requestStarted.Task;
    public Task CancellationObserved => _cancellationObserved.Task;

    private int _requestCount;
    private TaskCompletionSource _requestStarted = CreateSignal();
    private TaskCompletionSource _cancellationObserved = CreateSignal();

    public void ResetObservations()
    {
        Interlocked.Exchange(ref _requestCount, 0);
        Interlocked.Exchange(ref _requestStarted, CreateSignal());
        Interlocked.Exchange(ref _cancellationObserved, CreateSignal());
    }

    public int ObserveRequest()
    {
        _requestStarted.TrySetResult();
        return Interlocked.Increment(ref _requestCount);
    }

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
        var requestNumber = state.ObserveRequest();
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

        if (state.ResponseBody is { } body)
        {
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            };
        }

        return state.Enabled || requestNumber > state.FailAfterRequests
            ? new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable)
            : await base.SendAsync(request, cancellationToken);
    }
}
