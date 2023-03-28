using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;


namespace StepWise.OpenApi;

/// <summary>
/// Specifies that the controller method accepts a binary payload.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class BinaryContentAttribute : Attribute {}

public class BinaryPayloadFilter : IOperationFilter {
    public void Apply(OpenApiOperation operation, OperationFilterContext context) {
        var attribute = context.MethodInfo.GetCustomAttributes(typeof(BinaryContentAttribute), false).FirstOrDefault();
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
    }
}