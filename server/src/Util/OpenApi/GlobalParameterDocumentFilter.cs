using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Interfaces;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;


namespace StepWise.OpenApi;

public class GlobalParameterDocumentFilter : IDocumentFilter {
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        if (swaggerDoc != null && swaggerDoc.Components != null)
        {
            swaggerDoc.Components.Parameters.Add("apiVersion", new OpenApiParameter
            {
                Name = "apiVersion",
                In = ParameterLocation.Path,
                Required = true,
                Schema = new OpenApiSchema { Type = "string", Default = new OpenApiString(swaggerDoc.Info.Version)},
                Description = "The API version",
                Extensions = new Dictionary<string, IOpenApiExtension> {
                    ["x-ms-client-default"] = new OpenApiString(swaggerDoc.Info.Version)
                }
            });
        }
    }
}