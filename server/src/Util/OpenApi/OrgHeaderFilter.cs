using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;


namespace StepWise.OpenApi;

public class OrgIdDocumentFilter : IDocumentFilter {
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        if (swaggerDoc != null && swaggerDoc.Components != null)
        {
            swaggerDoc.Components.Parameters.Add("orgId", new OpenApiParameter
            {
                Name = "x-sw-org-id",
                In = ParameterLocation.Header,
                Required = true,
                Schema = new OpenApiSchema { Type = "integer" },
                Description = "The Org ID"
            });
        }
    }
}

public class OrgIdOperationFilter : IOperationFilter {
    public void Apply(OpenApiOperation operation, OperationFilterContext context) {
        _ = operation ?? throw new ArgumentNullException(nameof(operation));
        _ = context ?? throw new ArgumentNullException(nameof(context));

        if (operation.Parameters == null) {
            operation.Parameters = new List<OpenApiParameter>();
        }

        operation.Parameters.Add(new OpenApiParameter {
            Reference = new OpenApiReference { Id = "components/parameters/orgId", ExternalResource = "" }
        });
    }
}