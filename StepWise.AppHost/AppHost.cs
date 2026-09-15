using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);
var randomizePorts = builder.Configuration.GetValue("DcpPublisher:RandomizePorts", false);

var username = builder.AddParameter("pgusername");
var password = builder.AddParameter("pgpassword");
var postgres = builder.AddPostgres("postgres", userName: username, password: password, port: 5432)
    .WithImage("postgres:18");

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
        .WithDataVolume(isReadOnly: false)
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

public partial class Program;
