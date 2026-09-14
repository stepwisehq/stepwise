using System.Text.Json.Serialization;
using Asp.Versioning;
using FluentValidation;
using Json.Schema;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using ProtoBuf.Grpc.Server;
using Swashbuckle.AspNetCore.SwaggerGen;
using StepWise.FluentValidation;
using StepWise.OpenApi;
using StepWise.Server;

namespace StepWise.Api;

public static class ApiConfiguration {
    public static IServiceCollection AddStepWiseApi(this IServiceCollection services) {
        services.Configure<RouteOptions>(options => options.LowercaseUrls = true);
        services.Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true);
        services.AddCodeFirstGrpc();
        services.AddScoped<HttpContextLinkGenerator>();

        ValidatorOptions.Global.PropertyNameResolver = CamelCasePropertyNameResolver.ResolvePropertyName;

        services.AddControllers(options => {
            options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
        }).AddJsonOptions(options => {
            var enumConverter = new JsonStringEnumConverter();
            options.JsonSerializerOptions.Converters.Add(enumConverter);
        });
        services.AddApiVersioning(opts => {
            opts.DefaultApiVersion = new ApiVersion(1);
            opts.AssumeDefaultVersionWhenUnspecified = true;
        }).AddMvc().AddApiExplorer();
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

        services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
        services.AddSwaggerGen(o => {
            o.SwaggerDoc("v1", new OpenApiInfo { Title = "StepWise API", Version = "v1"});
            o.DocumentFilter<GlobalParameterDocumentFilter>();
            o.OperationFilter<SwaggerDefaultValues>();
            o.OperationFilter<BinaryPayloadFilter>();
            o.DocumentFilter<OrgIdDocumentFilter>();
            o.OperationFilter<OrgIdOperationFilter>();
            o.MapType<JsonSchema>(() => new OpenApiSchema { Type = "object" });
            o.EnableAnnotations();
        });
        return services;
    }

    public static IApplicationBuilder UseStepWiseOpenApi(this WebApplication app) {
        app.UseSwagger();
        app.UseSwaggerUI(options => {
            foreach (var description in app.DescribeApiVersions()) {
                var url = $"/swagger/{description.GroupName}/swagger.json";
                options.SwaggerEndpoint(url, description.GroupName.ToUpperInvariant());
            }
        });
        return app;
    }
}
