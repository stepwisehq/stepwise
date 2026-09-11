
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using MimeKit;
using StepWise.Configuration.Options;
using StepWise.Services.Mail;

namespace StepWise.Server.Test;

[CollectionDefinition(Name)]
public class ServerIntegrationCollection : ICollectionFixture<CustomWebApplicationFactory<Program>>
{
    public const string Name = "Server integration";
}

public class CustomWebApplicationFactory<TProgram>
    : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseEnvironment("Test");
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
