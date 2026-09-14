var builder = DistributedApplication.CreateBuilder(args);

var username = builder.AddParameter("pgusername");
var password = builder.AddParameter("pgpassword");
var postgres = builder.AddPostgres("postgres", userName: username, password: password, port: 5432)
    .WithContainerName("stepwise_postgres")
    .WithEndpoint("tcp", ep =>
    {
        ep.IsProxied = false;
        ep.TargetHost = "0.0.0.0";
    })
    .WithDataVolume(isReadOnly: false)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithImage("postgres:18");
var db = postgres.AddDatabase("stepwise");

var smtp = builder.AddContainer("smtp", "rnwood/smtp4dev")
    .WithHttpEndpoint(port: 3000, targetPort: 80)
    .WithEndpoint(targetPort: 25, name: "smtp");
var smtpEndpoint = smtp.GetEndpoint("smtp");

var server = builder.AddProject<Projects.StepWise_Server>("server")
    .WithReference(db, connectionName: "DefaultConnection")
    .WaitFor(db)
    .WithEnvironment("SW_Mail__Smtp__Host", smtpEndpoint.Property(EndpointProperty.Host))
    .WithEnvironment("SW_Mail__Smtp__Port", smtpEndpoint.Property(EndpointProperty.Port))
    .WaitFor(smtp);

builder.AddViteApp("ui", "../ui")
    .WithPnpm(install: false)
    .WithReference(server)
    // vite.config.ts terminates TLS with the repo's stepwise.local cert
    .WithEndpoint("http", e => { e.Port = 5001; e.UriScheme = "https"; })
    .WaitFor(server);

builder.Build().Run();
