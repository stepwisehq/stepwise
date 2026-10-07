using Microsoft.Extensions.Configuration;
using StepWise.AppHost;

#pragma warning disable ASPIRECERTIFICATES001

var builder = DistributedApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables(prefix: "SW_").AddCommandLine(args);
var semanticEnabled = builder.Configuration.GetValue<bool>("Search:SemanticEnabled");
var randomizePorts = builder.Configuration.GetValue("DcpPublisher:RandomizePorts", false);

var username = builder.AddParameter("pgusername");
var password = builder.AddParameter("pgpassword");
var postgres = builder.AddPostgres("postgres", userName: username, password: password, port: 5432)
    .WithImage("pgvector/pgvector:0.8.1-pg18-trixie");

if (randomizePorts)
{
    postgres.WithContainerRuntimeArgs("--tmpfs", "/var/lib/postgresql");
}
else
{
    postgres
        .WithContainerName("stepwise_postgres")
        .WithEndpoint("tcp", endpoint =>
        {
            endpoint.IsProxied = false;
            endpoint.TargetHost = "0.0.0.0";
        })
        // pgvector tags start with the extension version, so Aspire cannot infer the PostgreSQL 18 data path.
        .WithVolume(VolumeNameGenerator.Generate(postgres, "data"), "/var/lib/postgresql")
        .WithLifetime(ContainerLifetime.Persistent);
}

var db = postgres.AddDatabase("stepwise");

var smtp = builder.AddContainer("smtp", "rnwood/smtp4dev")
    .WithHttpEndpoint(port: 3000, targetPort: 80)
    .WithEndpoint(targetPort: 25, name: "smtp");
var smtpEndpoint = smtp.GetEndpoint("smtp");

var server = builder.AddProject<Projects.StepWise_Server>("server")
    .WithReference(db, connectionName: "DefaultConnection")
    .WaitFor(db)
    .WithEnvironment("SW_Search__SemanticEnabled", semanticEnabled.ToString())
    .WithEnvironment("SW_Mail__Smtp__Host", smtpEndpoint.Property(EndpointProperty.Host))
    .WithEnvironment("SW_Mail__Smtp__Port", smtpEndpoint.Property(EndpointProperty.Port))
    .WaitFor(smtp);

if (semanticEnabled)
{
    var featureEmbeddings = builder.AddTeiEmbedding(
        TeiEmbeddingResource.ConnectionName,
        "stepwise-tei-models");
    server.WithEnvironment(
        $"ConnectionStrings__{TeiEmbeddingResource.ConnectionName}",
        featureEmbeddings.GetConnectionString())
        .WaitFor(featureEmbeddings);
}

if (builder.ExecutionContext.IsRunMode && builder.Configuration.GetValue<bool>("Assistant:Enabled")) {
    server.WithEnvironment("SW_Assistant__Enabled", "true");
    var endpoint = builder.Configuration["Assistant:Endpoint"];
    if (!string.IsNullOrWhiteSpace(endpoint)) {
        server.WithEnvironment("SW_Assistant__Endpoint", endpoint)
            .WithEnvironment("SW_Assistant__Model", builder.Configuration["Assistant:Model"] ?? AssistantResource.Model)
            .WithEnvironment("SW_Assistant__ApiKey", builder.Configuration["Assistant:ApiKey"] ?? "local");
    }
    else {
        var model = builder.AddAssistantModel();
        if (!randomizePorts) {
            model.WithLifetime(ContainerLifetime.Persistent)
                .WithEndpoint("http", endpoint => {
                    endpoint.Port = 8000;
                    endpoint.IsProxied = false;
                });
        }
        server.WithEnvironment("SW_Assistant__Endpoint", ReferenceExpression.Create($"{model.GetEndpoint("http")}/v1"))
            .WithEnvironment("SW_Assistant__Model", AssistantResource.Model)
            .WaitFor(model);
    }
}

var ui = builder.AddViteApp("ui", "../ui")
    .WithPnpm(install: false)
    .WithReference(server)
    .WithHttpsDeveloperCertificate()
    .WithEndpoint("http", endpoint => endpoint.Port = 5001)
    .WaitFor(server);

server.WithEnvironment("SW_UiBaseUrl", ui.GetEndpoint("http"));

if (builder.ExecutionContext.IsRunMode)
{
    builder.AddJavaScriptApp("mcp-inspector", "..", "mcp:inspect")
        .WithPnpm(install: false)
        .WithArgs("--server-url", ReferenceExpression.Create($"{server.GetEndpoint("https")}/mcp"))
        .WithEnvironment("MCP_AUTO_OPEN_ENABLED", "false")
        .WithEnvironment("MCP_INSPECTOR_SECRET_STORE", "memory")
        .WithHttpEndpoint(name: "http", env: "CLIENT_PORT", isProxied: false)
        .WithHttpEndpoint(name: "sandbox", env: "MCP_SANDBOX_PORT", isProxied: false)
        .WithHttpEndpoint(name: "apps", env: "MCP_APP_ORIGIN_PORT", isProxied: false)
        .WaitFor(server)
        .WithExplicitStart();

    builder.AddJavaScriptApp("storybook", "../ui", "storybook")
        .WithPnpm(install: false)
        .WithReference(server)
        .WithHttpEndpoint(port: 6006, env: "SBCONFIG_PORT")
        .WithExplicitStart();
}

builder.Build().Run();

public partial class Program;
