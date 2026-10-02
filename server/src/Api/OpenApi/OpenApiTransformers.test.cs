using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using Xunit;

namespace StepWise.OpenApi;

public class OpenApiTransformersTests
{
    [Fact]
    public void FinalizeDocument_WithoutBulkResponse_AppliesGenericFinalization()
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
            },
            Extensions = new Dictionary<string, IOpenApiExtension>
            {
                ["x-stepwise-required-properties"] = new JsonNodeExtension(new JsonArray("name")),
            },
        };
        var operation = new OpenApiOperation
        {
            Parameters =
            [
                new OpenApiParameter { Name = "api-version", In = ParameterLocation.Query },
            ],
            RequestBody = new OpenApiRequestBody { Required = false },
            Extensions = new Dictionary<string, IOpenApiExtension>
            {
                ["x-stepwise-request-body-required"] = new JsonNodeExtension(JsonValue.Create(true)!),
            },
        };
        var document = CreateDocument(new Dictionary<string, IOpenApiSchema>
        {
            ["SampleDto"] = schema,
        });
        var path = new OpenApiPathItem();
        path.AddOperation(HttpMethod.Post, operation);
        document.Paths.Add("/sample", path);

        StepWiseOpenApiTransformer.FinalizeDocument(document);

        Assert.Equal(["name"], Assert.IsAssignableFrom<ISet<string>>(schema.Required));
        Assert.DoesNotContain("x-stepwise-required-properties", schema.Extensions);
        Assert.False(schema.AdditionalPropertiesAllowed);
        Assert.Empty(operation.Parameters);
        Assert.True(operation.RequestBody.Required);
        Assert.DoesNotContain("x-stepwise-request-body-required", operation.Extensions);
    }

    [Fact]
    public void FinalizeDocument_WithSubsetOfFeatureSchemas_AppliesAvailableAdjustments()
    {
        var bulkResponse = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["values"] = new OpenApiSchema(),
            },
        };
        var fileInfo = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["name"] = new OpenApiSchema { Type = JsonSchemaType.String },
            },
        };
        var document = CreateDocument(new Dictionary<string, IOpenApiSchema>
        {
            ["BulkResponseCreateDto"] = bulkResponse,
            ["ResponseDto"] = new OpenApiSchema(),
            ["InputType"] = new OpenApiSchema { Type = JsonSchemaType.String },
            ["FileInfoDto"] = fileInfo,
        });

        StepWiseOpenApiTransformer.FinalizeDocument(document);

        var values = Assert.IsType<OpenApiSchema>(bulkResponse.Properties!["values"]);
        Assert.IsType<OpenApiSchemaReference>(values.AdditionalProperties);
        var response = Assert.IsType<OpenApiSchema>(document.Components!.Schemas!["ResponseDto"]);
        Assert.Equal(["type"], Assert.IsAssignableFrom<ISet<string>>(response.Required));
        Assert.IsType<OpenApiSchemaReference>(response.Properties!["type"]);
        Assert.Equal(JsonSchemaType.String | JsonSchemaType.Null,
            Assert.IsType<OpenApiSchema>(fileInfo.Properties!["name"]).Type);
        Assert.DoesNotContain("ProblemDetails", document.Components.Schemas);
        Assert.DoesNotContain("DocMaterialDto", document.Components.Schemas);
        Assert.DoesNotContain("ICommit", document.Components.Schemas);
    }

    private static OpenApiDocument CreateDocument(Dictionary<string, IOpenApiSchema> schemas) => new()
    {
        Info = new OpenApiInfo(),
        Paths = new OpenApiPaths(),
        Components = new OpenApiComponents { Schemas = schemas },
    };
}
