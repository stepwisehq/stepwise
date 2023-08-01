using System.Reflection;
using Serilog;

using StepWise.Extensibility;
using StepWise.Orchestration.TaskRunner;
using StepWise.Orchestration.Tasks;
using StepWise.Runner.Tasks;

AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);


var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddEnvironmentVariables(prefix: "SW_");
builder.Services.AddSerilog(configure => {
    configure
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext();
});
builder.Services.Configure<RunnerOpts>(builder.Configuration);
builder.Services.AddStepWisePlugins();
builder.Services.AddHostedService<TaskRunner>();

var host = builder.Build();
host.Run();