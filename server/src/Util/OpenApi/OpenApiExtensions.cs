using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;


namespace StepWise.OpenApi;

/// <summary>
/// Specifies that the controller method accepts a binary payload.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class FileUploadAttribute : Attribute {}

public class BinaryPayloadFilter : IOperationFilter {
    public void Apply(OpenApiOperation operation, OperationFilterContext context) {
        var attribute = context.MethodInfo.GetCustomAttributes(typeof(FileUploadAttribute), false).FirstOrDefault();
        if (attribute == null) return;

        operation.RequestBody = new OpenApiRequestBody {
            Content = new Dictionary<string, OpenApiMediaType>() {
                {
                    "application/octet-stream",
                    new OpenApiMediaType {
                        Schema = new OpenApiSchema {
                            Type = "string",
                            Format = "binary"
                        }
                    }
                }
        }};

        var opParams = new List<OpenApiParameter>() {
            new OpenApiParameter() {
                Name = "Content-Type",
                In = ParameterLocation.Header,
                Required = true,
                Schema = new OpenApiSchema { Type = "string" }
            },
            new OpenApiParameter() {
                Name = "Content-Length",
                In = ParameterLocation.Header,
                Required = true,
                Schema = new OpenApiSchema { Type = "integer" }
            },
            new OpenApiParameter() {
                Name = "x-sw-filename",
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema { Type = "string" }
            },
        };
        opParams.ForEach(p => operation.Parameters.Add(p));

        operation.Parameters = operation.Parameters.Where(p => p.Name != "dto").ToList();

        foreach (var param in operation.Parameters) { if (param.Name == "org") param.Schema.Type = "integer"; }
    }
}