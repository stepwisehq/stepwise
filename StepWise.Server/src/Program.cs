using StepWise.Admin;
using StepWise.Api;
using StepWise.Assistant;
using StepWise.Auth;
using StepWise.Configuration.Options;
using StepWise.ConnectedApps;
using StepWise.Data;
using StepWise.Documents;
using StepWise.Extensibility;
using StepWise.Files;
using StepWise.Inference;
using StepWise.Jobs;
using StepWise.Mcp;
using StepWise.Orchestration;
using StepWise.Organizations;
using StepWise.Plugins;
using StepWise.Pages;
using StepWise.Pages.Mcp;
using StepWise.Search;
using StepWise.Secrets;
using StepWise.Services.Mail;
using StepWise.Startup;
using StepWise.Signaling;
using StepWise.Workspaces;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables(prefix: "SW_").AddCommandLine(args);
builder.AddServiceDefaults(includeOpenTelemetryLogging: false);
builder.AddStepWiseTelemetry();
builder.Services.Configure<StepWiseOptions>(builder.Configuration);

builder.Services.AddStepWiseApi();
builder.Services.AddStepWiseDatabase(builder.Configuration, builder.Environment);
builder.Services.AddStepWiseSignaling();
builder.Services.AddStepWiseSearch(builder.Configuration);
builder.Services.AddStepWiseDataProtection(builder.Configuration);
builder.Services.AddStepWiseMail(builder.Configuration);

builder.Services.AddStepWiseAdmin();
builder.Services.AddStepWiseRunner();
builder.Services.AddStepWisePlugins();
builder.Services.AddStepWiseFiles();
builder.Services.AddStepWiseOrganizations();
builder.Services.AddStepWiseWorkspaces();
builder.Services.AddStepWiseJobs();
builder.Services.AddStepWiseDocuments();
builder.Services.AddStepWisePages();
builder.Services.AddStepWiseSecrets();
builder.Services.AddStepWiseAuth(builder.Configuration);
builder.Services.AddStepWiseOrchestration();
builder.Services.AddStepWiseMcp(builder.Configuration);
builder.Services.AddStepWiseInference(builder.Configuration);
builder.Services.AddStepWiseAssistant(builder.Configuration);

var isMcpEnabled = builder.Configuration.GetValue<bool>("Mcp:Enabled");
if (builder.Configuration.GetValue<bool>("ConnectedApps:Enabled")) {
    if (isMcpEnabled)
        throw new InvalidOperationException("Connected Apps cannot run with fixed-account MCP enabled.");

    builder.Services.AddStepWiseConnectedApps(builder.Configuration.GetSection("ConnectedApps"), builder.Environment,
        McpFeature.ResourcePath, new("stepwise-codex", "Codex", new("http://127.0.0.1/callback")));
}

if (isMcpEnabled)
    builder.Services.AddMcpServer().WithTools<PageSearchTool>().WithTools<PageReadTool>();

var app = builder.Build();

app.UseStaticFiles();
app.UseAdmin();

#if DEBUG
var enableDevelopmentEndpoints = true;
#else
var enableDevelopmentEndpoints = app.Environment.IsDevelopment();
#endif

if (enableDevelopmentEndpoints) {
    app.UseDeveloperExceptionPage();
}
app.UseForwardedHeaders();
app.UseConnectedApps();
if (enableDevelopmentEndpoints) {
    app.UseMigrationsEndPoint();
    app.UseStepWiseOpenApi();
}

await app.InitializeApplicationAsync();

app.UseRouting();
app.UseOrganizationContext();
app.UseCors("Any");
app.UseAuthentication();
app.UseAuthorization();
app.UseMcpContext();

app.MapControllers();
app.MapConnectedApps();
app.MapDocuments();
app.MapPages();
app.MapStepWiseMcp();
app.MapAssistant();
app.MapDefaultEndpoints();
app.MapFallbackToFile("index.html");

await app.RunAsync();

public partial class Program { }
