using System.Text.Json;
using System.Text.Json.Serialization;
using Asp.Versioning;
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
using StepWise.Server;

namespace StepWise.Api;

public static class ApiConfiguration {
    public static IServiceCollection AddStepWiseApi(this IServiceCollection services) {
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

        services.AddApiVersioning(options => {
            options.DefaultApiVersion = new ApiVersion(1);
            options.AssumeDefaultVersionWhenUnspecified = true;
        }).AddMvc().AddApiExplorer().AddOpenApi(options => {
            options.Document.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0;
            var transformer = new StepWiseOpenApiTransformer(options.Description);
            options.Document.AddSchemaTransformer(transformer);
            options.Document.AddOperationTransformer(transformer);
            options.Document.AddDocumentTransformer(transformer);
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

    public static IApplicationBuilder UseStepWiseOpenApi(this WebApplication app) {
        app.MapGet("/swagger/v1/swagger.json", () => Results.Json(CreateLegacyV1Document()))
            .ExcludeFromDescription();
        app.MapOpenApi("/swagger/{documentName}/swagger.json").WithDocumentPerVersion();
        app.UseSwaggerUI(options => {
            foreach (var description in app.DescribeApiVersions()) {
                var url = $"/swagger/{description.GroupName}/swagger.json";
                options.SwaggerEndpoint(url, description.GroupName.ToUpperInvariant());
            }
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
