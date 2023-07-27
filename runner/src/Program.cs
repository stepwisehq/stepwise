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

registry.Register<HttpReq>("HttpReq");
builder.Services.AddSingleton(registry);


var host = builder.Build();


// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

// AppDomain.CurrentDomain.GetAssemblies().ToList().ForEach(assembly => {
//     Console.WriteLine(assembly.GetName().Name);
// });

host.Run();