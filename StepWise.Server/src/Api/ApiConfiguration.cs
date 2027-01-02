using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using ProtoBuf.Grpc.Server;
using StepWise.Configuration.Options;
using StepWise.FluentValidation;
using StepWise.OpenApi;
using StepWise.Organizations;
using StepWise.Server;

namespace StepWise.Api;

public class SkipApiDefaultsAttribute : Attribute;

public static class ApiConfiguration {
    public static void ProtectBrowserInteraction(this IHeaderDictionary headers) {
        headers.ContentSecurityPolicy = "frame-ancestors 'none'; base-uri 'none'";
        headers["Referrer-Policy"] = "no-referrer";
        headers.CacheControl = "no-store";
    }

    public static IServiceCollection AddStepWiseApi(this IServiceCollection services) {
        // Any workspace document can host the account settings dialog.
        services.Configure<StaticFileOptions>(options => options.OnPrepareResponse = file => {
            if (file.File.Name == "index.html")
                file.Context.Response.Headers.ProtectBrowserInteraction();
        });

        services.AddOptions<StepWiseOptions>()
            .Validate(options => options.UiBaseUrl is null ||
                options.UiBaseUrl.IsAbsoluteUri && options.UiBaseUrl.Scheme is "http" or "https" &&
                string.IsNullOrEmpty(options.UiBaseUrl.Query) && string.IsNullOrEmpty(options.UiBaseUrl.Fragment),
                "UiBaseUrl must be an absolute HTTP(S) UI URL without a query or fragment.")
            .ValidateOnStart();
        services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
        services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
        services.AddCodeFirstGrpc();
        services.AddScoped<HttpContextLinkGenerator>();

        ValidatorOptions.Global.PropertyNameResolver = CamelCasePropertyNameResolver.ResolvePropertyName;

        services.AddControllers(options => {
            options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        }).AddJsonOptions(options => {
            ConfigureJson(options.JsonSerializerOptions);
        });
        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

        services.AddOpenApi("1", options => {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
            var transformer = new StepWiseOpenApiTransformer();
            options.AddSchemaTransformer(transformer);
            options.AddOperationTransformer(transformer);
            options.AddDocumentTransformer(transformer);
        });
        services.PostConfigureAll<OpenApiOptions>(options =>
            options.AddDocumentTransformer(new StepWiseOpenApiFinalizer()));
        services.AddSignalR();


        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor |
                ForwardedHeaders.XForwardedHost |
                ForwardedHeaders.XForwardedProto;
        });

        services.AddCors(options =>
        {
            options.AddPolicy(name: "Any", policy  => {
                policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod();
            });
        });

        return services;
    }

    public static void UseStepWiseApiDefaults(this IApplicationBuilder app) {
        app.UseWhen(context => context.GetEndpoint()?.Metadata.GetMetadata<SkipApiDefaultsAttribute>() is null, branch => {
            branch.UseOrganizationContext();
            branch.UseCors("Any");
        });
    }

    public static IApplicationBuilder UseStepWiseOpenApi(this WebApplication app) {
        app.MapGet("/swagger/v1/swagger.json", () => Results.Json(CreateLegacyV1Document()))
            .ExcludeFromDescription();
        app.MapOpenApi("/swagger/{documentName}/swagger.json");
        app.UseSwaggerUI(options => {
            options.SwaggerEndpoint("/swagger/1/swagger.json", "1");
        });
        return app;
    }

    private static void ConfigureJson(JsonSerializerOptions options) =>
        options.Converters.Add(new JsonStringEnumConverter());

    private static object CreateLegacyV1Document() => new {
        openapi = "3.0.1",
        info = new { title = "StepWise API", version = "v1" },
        paths = new { },
        components = new {
            parameters = new Dictionary<string, object> {
                ["apiVersion"] = new Dictionary<string, object> {
                    ["name"] = "apiVersion",
                    ["in"] = "path",
                    ["description"] = "The API version",
                    ["required"] = true,
                    ["schema"] = new { type = "string", @default = "v1" },
                    ["x-ms-client-default"] = "v1",
                },
                ["orgId"] = new {
                    name = "x-sw-org-id",
                    @in = "header",
                    description = "The Org ID",
                    required = true,
                    schema = new { type = "integer" },
                },
            },
        },
    };
}
