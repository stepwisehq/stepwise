using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using StepWise.OpenApi;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class OpenApiIntegrationTests(ServerIntegrationFixture fixture)
{
    private static readonly HashSet<string> HttpMethods =
        ["get", "put", "post", "delete", "patch", "head", "options", "trace"];

    private static readonly string[] UploadOperationIds =
    [
        "DocAttachmentCreate",
        "FileCreateInOrg",
        "ExecutionAttachmentCreate",
        "ExecutionStepAttachmentCreate",
    ];

    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;

#if DEBUG
    [Fact]
    public async Task Documents_AnonymousRequest_GeneratesValidContract()
    {
        var document = await GetDocument("/swagger/1/swagger.json");
        var operations = GetOperations(document).ToArray();

        Assert.StartsWith("3.0.", document["openapi"]!.GetValue<string>());
        var expectedInfo = JsonSerializer.SerializeToNode(new
        {
            title = "StepWise API",
            description = "Agile automation platform.",
            version = "1",
        });
        Assert.True(JsonNode.DeepEquals(expectedInfo, document["info"]));
        Assert.NotEmpty(document["paths"]!.AsObject());
        Assert.NotEmpty(operations);
        Assert.Equal(operations.Length, operations.Select(item => item.OperationId).Distinct().Count());

        AssertAllReferencesResolve(document);
    }

    [Fact]
    public async Task Documents_FileDownloadAction_IsExcludedWhileUploadRemains()
    {
        var document = await GetDocument("/swagger/1/swagger.json");
        Assert.DoesNotContain("/f/{orgId}/{fileId}", document["paths"]!.AsObject().Select(path => path.Key));
        var operations = GetOperations(document).Select(operation => operation.OperationId).ToArray();
        Assert.DoesNotContain("FileGet", operations);
        Assert.Contains("FileCreateInOrg", operations);
    }

    [Fact]
    public async Task Documents_SharedParametersAndUploads_PreserveClientShape()
    {
        var document = await GetDocument("/swagger/1/swagger.json");
        var operations = GetOperations(document).ToArray();
        var parameters = document["components"]!["parameters"]!.AsObject();
        var expectedApiVersion = JsonSerializer.SerializeToNode(new Dictionary<string, object>
        {
            ["name"] = "apiVersion",
            ["in"] = "path",
            ["description"] = "The API version",
            ["required"] = true,
            ["schema"] = new { type = "string", @default = "1" },
            ["x-ms-client-default"] = "1",
        });
        var expectedOrgId = JsonSerializer.SerializeToNode(new
        {
            name = "x-sw-org-id",
            @in = "header",
            description = "The Org ID",
            required = true,
            schema = new { type = "integer" },
        });

        Assert.True(JsonNode.DeepEquals(expectedApiVersion, parameters["apiVersion"]));
        Assert.True(JsonNode.DeepEquals(expectedOrgId, parameters["orgId"]));

        foreach (var operation in operations.Select(item => item.Operation))
        {
            var references = operation["parameters"]!.AsArray()
                .Select(parameter => parameter!["$ref"]?.GetValue<string>())
                .Where(reference => reference is not null)
                .ToHashSet();
            Assert.Contains("#/components/parameters/apiVersion", references);
            Assert.Contains("#/components/parameters/orgId", references);
        }

        foreach (var operationId in UploadOperationIds)
        {
            var operation = operations.Single(item => item.OperationId == operationId).Operation;
            var content = operation["requestBody"]!["content"]!.AsObject();
            var expectedContent = JsonSerializer.SerializeToNode(new
            {
                type = "string",
                format = "binary",
            });
            Assert.Single(content);
            Assert.True(JsonNode.DeepEquals(
                expectedContent,
                content["application/octet-stream"]!["schema"]));

            var headers = operation["parameters"]!.AsArray()
                .Where(parameter => parameter?["in"]?.GetValue<string>() == "header")
                .ToDictionary(
                    parameter => parameter!["name"]!.GetValue<string>(),
                    parameter => parameter!.AsObject());
            Assert.True(headers["Content-Type"]["required"]!.GetValue<bool>());
            Assert.Equal("string", headers["Content-Type"]["schema"]!["type"]!.GetValue<string>());
            Assert.True(headers["Content-Length"]["required"]!.GetValue<bool>());
            Assert.Equal("integer", headers["Content-Length"]["schema"]!["type"]!.GetValue<string>());
            Assert.True(headers["x-sw-filename"]["required"]!.GetValue<bool>());
            Assert.DoesNotContain(operation["parameters"]!.AsArray(), parameter =>
                parameter?["name"]?.GetValue<string>() == "dto");
        }
    }

    [Fact]
    public async Task Documents_CustomSchemaTransforms_PreserveClientShapes()
    {
        var document = await GetDocument("/swagger/1/swagger.json");
        var schemas = document["components"]!["schemas"]!.AsObject();
        var expectedSchemas = new Dictionary<string, JsonNode?>
        {
            ["JsonNode"] = JsonSerializer.SerializeToNode(new
            {
                type = "object",
                properties = new
                {
                    options = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/JsonNodeOptions" },
                    parent = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/JsonNode" },
                    root = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/JsonNode" },
                },
                additionalProperties = false,
            }),
            ["JsonNodeOptions"] = JsonSerializer.SerializeToNode(new
            {
                type = "object",
                properties = new
                {
                    propertyNameCaseInsensitive = new { type = "boolean" },
                },
                additionalProperties = false,
            }),
            ["ResponseDto"] = JsonSerializer.SerializeToNode(new
            {
                required = new[] { "type" },
                type = "object",
                properties = new
                {
                    type = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/InputType" },
                    value = new { nullable = true },
                },
                additionalProperties = false,
            }),
        };

        foreach (var (schemaName, expected) in expectedSchemas)
        {
            Assert.True(
                JsonNode.DeepEquals(expected, schemas[schemaName]),
                $"Schema '{schemaName}' does not have the expected custom shape.");
        }

        var bulkValues = schemas["BulkResponseCreateDto"]!["properties"]!["values"];
        var expectedBulkValues = JsonSerializer.SerializeToNode(new
        {
            type = "object",
            additionalProperties = new Dictionary<string, string>
            {
                ["$ref"] = "#/components/schemas/ResponseDto",
            },
            nullable = true,
        });
        Assert.True(JsonNode.DeepEquals(expectedBulkValues, bulkValues));

        var fileName = schemas["FileInfoDto"]!["properties"]!["name"];
        Assert.True(JsonNode.DeepEquals(
            JsonSerializer.SerializeToNode(new { type = "string", nullable = true }),
            fileName));
    }

    [Fact]
    public async Task Versioning_ProductionAndLegacyDocumentsRemainSeparated()
    {
        var production = await GetDocument("/swagger/1/swagger.json");
        var legacy = await GetDocument("/swagger/v1/swagger.json");

        Assert.Equal("1", production["info"]!["version"]!.GetValue<string>());
        Assert.NotEmpty(production["paths"]!.AsObject());
        Assert.Equal("v1", legacy["info"]!["version"]!.GetValue<string>());
        Assert.Empty(legacy["paths"]!.AsObject());
    }

    [Fact]
    public async Task Versioning_UnsupportedVersionDoesNotMatchAndVersionNeutralRouteIsNotRejected()
    {
        var client = _factory.CreateClient();

        var unsupported = await client.GetAsync("/api/v999/auth");
        var versionNeutral = await client.GetAsync($"/f/0/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, unsupported.StatusCode);
        Assert.NotEqual(HttpStatusCode.BadRequest, versionNeutral.StatusCode);
    }
#else
    [Fact]
    public async Task Release_DevelopmentExposesOpenApiAndProductionDoesNot()
    {
        await using var developmentFactory = new CustomWebApplicationFactory<Program>(
            fixture.ConnectionString,
            Environments.Development);
        var developmentClient = developmentFactory.CreateClient();
        var developmentDocument = await developmentClient.GetAsync("/swagger/1/swagger.json");
        var developmentSwaggerUi = await developmentClient.GetAsync("/swagger/index.html");

        Assert.Equal("application/json", developmentDocument.Content.Headers.ContentType?.MediaType);
        Assert.Contains("\"openapi\": \"3.0.", await developmentDocument.Content.ReadAsStringAsync());
        Assert.Contains("Swagger UI", await developmentSwaggerUi.Content.ReadAsStringAsync());

        var client = _factory.CreateClient(new() { AllowAutoRedirect = false });

        var document = await client.GetAsync("/swagger/1/swagger.json");
        var swaggerUi = await client.GetAsync("/swagger/index.html");

        Assert.NotEqual("application/json", document.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("\"openapi\"", await document.Content.ReadAsStringAsync());
        Assert.DoesNotContain("Swagger UI", await swaggerUi.Content.ReadAsStringAsync());
    }
#endif

    [Fact]
    public async Task VersionMetadata_DeprecatedAndSunsetDescriptionIsPreserved()
    {
        var sunsetDate = new DateTimeOffset(2030, 1, 2, 0, 0, 0, TimeSpan.Zero);
        var description = new ApiVersionDescription(
            new ApiVersion(2),
            "2",
            deprecated: true,
            new SunsetPolicy(sunsetDate));
        var transformer = new StepWiseOpenApiTransformer(description);
        var document = new OpenApiDocument
        {
            Info = new OpenApiInfo(),
            Paths = new OpenApiPaths(),
        };
        var context = new OpenApiDocumentTransformerContext
        {
            ApplicationServices = new ServiceCollection().BuildServiceProvider(),
            DescriptionGroups = [],
            DocumentName = "2",
        };

        await transformer.TransformAsync(document, context, CancellationToken.None);

        Assert.Equal("2", document.Info.Version);
        Assert.Contains("This API version has been deprecated.", document.Info.Description);
        Assert.Contains(sunsetDate.Date.ToShortDateString(), document.Info.Description);
    }

#if DEBUG
    private async Task<JsonObject> GetDocument(string path)
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
    }

    private static IEnumerable<(string OperationId, JsonObject Operation)> GetOperations(JsonObject document)
    {
        foreach (var path in document["paths"]!.AsObject())
        {
            foreach (var method in path.Value!.AsObject().Where(item => HttpMethods.Contains(item.Key)))
            {
                var operation = method.Value!.AsObject();
                yield return (operation["operationId"]!.GetValue<string>(), operation);
            }
        }
    }

    private static void AssertAllReferencesResolve(JsonObject document)
    {
        foreach (var reference in FindReferences(document))
        {
            Assert.StartsWith("#/", reference);
            JsonNode? target = document;
            foreach (var segment in reference[2..].Split('/'))
            {
                var propertyName = segment.Replace("~1", "/").Replace("~0", "~");
                target = target?[propertyName];
            }

            Assert.NotNull(target);
        }
    }

    private static IEnumerable<string> FindReferences(JsonNode node)
    {
        if (node is JsonObject jsonObject)
        {
            if (jsonObject["$ref"] is JsonValue reference)
            {
                yield return reference.GetValue<string>();
            }

            foreach (var child in jsonObject.Select(item => item.Value).Where(value => value is not null))
            {
                foreach (var nested in FindReferences(child!))
                {
                    yield return nested;
                }
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var child in jsonArray.Where(value => value is not null))
            {
                foreach (var nested in FindReferences(child!))
                {
                    yield return nested;
                }
            }
        }
    }

#endif
}
