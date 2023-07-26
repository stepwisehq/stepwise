using StepWise.Orchestration.TaskRunner;

AppContext.SetSwitch(
    "System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<TaskRunner>();

var host = builder.Build();

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

AppDomain.CurrentDomain.GetAssemblies().ToList().ForEach(assembly => {
    Console.WriteLine(assembly.GetName().Name);
});

host.Run();