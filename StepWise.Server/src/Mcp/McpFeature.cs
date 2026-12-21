using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore;
using StepWise.Server;
using StepWise.Services;
using StepWise.Data.Models;

namespace StepWise.Mcp;

public static class McpFeature {
    public const string ResourcePath = "/mcp";

    public static IServiceCollection AddStepWiseMcp(this IServiceCollection services, IConfiguration configuration) {
        services.AddOptions<McpOptions>()
            .Bind(configuration.GetSection("Mcp"))
            .Validate(options => !options.Enabled || options.UserId != Guid.Empty, "Mcp:UserId must identify an existing user.")
            .Validate(options => !options.Enabled || options.OrganizationId > 0, "Mcp:OrganizationId must identify an existing organization.")
            .ValidateOnStart();

        if (configuration.GetValue<bool>("Mcp:Enabled")) {
            services.AddMcpServer()
                .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless);
        }
        return services;
    }

    public static IApplicationBuilder UseMcpContext(this IApplicationBuilder app) {
        app.Use(async (context, next) => {
            if (context.GetEndpoint()?.Metadata.GetMetadata<McpEndpoint>() is null) {
                await next(context);
                return;
            }

            var services = context.RequestServices;
            var options = services.GetRequiredService<IOptions<McpOptions>>().Value;
            var db = services.GetRequiredService<StepWiseDbContext>();
            if (!await db.Users.AnyAsync(user => user.Id == options.UserId, context.RequestAborted))
                throw new InvalidOperationException("Mcp:UserId does not identify an existing user.");
            if (!await db.Orgs.AnyAsync(org => org.Id == options.OrganizationId, context.RequestAborted))
                throw new InvalidOperationException("Mcp:OrganizationId does not identify an existing organization.");

            context.User = await services.GetRequiredService<AuthService>().GetClaimsPrincipalFor(options.UserId);
            services.GetRequiredService<UserAccessor>().SetUser(context.User);
            services.GetRequiredService<OrgAccessor>().Id = options.OrganizationId;
            await next(context);
        });
        return app;
    }

    public static IEndpointRouteBuilder MapStepWiseMcp(this IEndpointRouteBuilder app) {
        if (app.ServiceProvider.GetRequiredService<IOptions<McpOptions>>().Value.Enabled)
            app.MapMcp(ResourcePath).WithMetadata(new McpEndpoint()).AllowAnonymous();
        else
            app.Map(ResourcePath, () => Results.NotFound()).AllowAnonymous();
        return app;
    }

    private record McpEndpoint;
}

public class McpOptions {
    public bool Enabled { get; set; }
    public Guid UserId { get; set; }
    public int OrganizationId { get; set; }
}
