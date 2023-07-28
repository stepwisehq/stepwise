using System.Reflection;
using Serilog;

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
builder.Services.AddHostedService<TaskRunner>();

var registry = new TaskRegistry();
builder.Services.AddSingleton(registry);
var pluginHost = new PluginHost(registry);

// Register plugins from the tasks project
AppDomain.CurrentDomain.GetAssemblies()
    .Where(a => a.GetName().Name == "StepWise.Tasks")
    .SelectMany(a => a.GetTypes())
    .Where(type => type.IsAssignableTo(typeof(IPlugin)) && !type.IsInterface && !type.IsAbstract)
    .ToList()
    .ForEach(type => {
        var plugin = (IPlugin) Activator.CreateInstance(type)!;
        plugin.Activate(pluginHost);
    });

var host = builder.Build();
host.Run();