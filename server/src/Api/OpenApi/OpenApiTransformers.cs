using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace StepWise.OpenApi;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true)]
public class FileUploadAttribute : Attribute;

public class StepWiseOpenApiTransformer(ApiVersionDescription description) :
    IOpenApiSchemaTransformer,
    IOpenApiOperationTransformer,
    IOpenApiDocumentTransformer
{
    private const string RequestBodyRequiredMarker = "x-stepwise-request-body-required";
    private const string RequiredPropertiesMarker = "x-stepwise-required-properties";
    private static readonly string[] UploadHeaders = ["Content-Type", "Content-Length", "x-sw-filename"];
    private static readonly string[] TagOrder =
        ["Auth", "Docs", "Files", "Orchestration", "Orgs", "Runbooks", "Secrets", "Users", "Workspaces"];

    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        var type = context.JsonPropertyInfo?.PropertyType ?? context.JsonTypeInfo.Type;
        var required = HasRequiredAttribute(context.JsonPropertyInfo);
        schema.Metadata?.Remove("x-is-nullable-property");
        ApplyPrimitiveType(schema, type, required);

        if (context.JsonTypeInfo.Kind == JsonTypeInfoKind.Object)
        {
            schema.Required = new SortedSet<string>(context.JsonTypeInfo.Properties
                .Where(HasRequiredAttribute)
                .Select(property => property.Name));
            schema.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            schema.Extensions[RequiredPropertiesMarker] = new JsonNodeExtension(
                new JsonArray(schema.Required.Select(name => (JsonNode?)JsonValue.Create(name)).ToArray()));
            schema.AdditionalPropertiesAllowed = false;
        }

        return Task.CompletedTask;
    }

    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        operation.Parameters ??= [];

        var versionParameterIndex = operation.Parameters
            .Select((parameter, index) => (parameter, index))
            .FirstOrDefault(item => item.parameter is OpenApiParameter { Name: "apiVersion" }).index;

        var versionReference = new OpenApiParameterReference("apiVersion", context.Document);
        if (versionParameterIndex > 0 || operation.Parameters.FirstOrDefault() is OpenApiParameter { Name: "apiVersion" })
        {
            operation.Parameters[versionParameterIndex] = versionReference;
        }
        else
        {
            operation.Parameters.Add(versionReference);
        }

        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<FileUploadAttribute>().Any())
        {
            ConfigureUpload(operation);
        }

        operation.Parameters.Add(new OpenApiParameterReference("orgId", context.Document));
        NormalizeOperation(operation, context.Description.ParameterDescriptions);
        return Task.CompletedTask;
    }

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var version = description.ApiVersion.ToString();
        document.Info.Title = "StepWise API";
        document.Info.Version = version;
        document.Info.Description = BuildDescription(description);
        ConfigureSharedParameters(document, version);

        return Task.CompletedTask;
    }

    internal static void ConfigureSharedParameters(OpenApiDocument document, string version)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.Parameters ??= new Dictionary<string, IOpenApiParameter>();
        document.Components.Parameters["apiVersion"] = new OpenApiParameter
        {
            Name = "apiVersion",
            In = ParameterLocation.Path,
            Description = "The API version",
            Required = true,
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Default = JsonValue.Create(version),
            },
            Extensions = new Dictionary<string, IOpenApiExtension>
            {
                ["x-ms-client-default"] = new JsonNodeExtension(JsonValue.Create(version)!),
            },
        };
        document.Components.Parameters["orgId"] = new OpenApiParameter
        {
            Name = "x-sw-org-id",
            In = ParameterLocation.Header,
            Description = "The Org ID",
            Required = true,
            Schema = new OpenApiSchema { Type = JsonSchemaType.Integer },
        };
    }

    internal static void FinalizeDocument(OpenApiDocument document)
    {
        document.Servers = null;
        document.Tags = null;
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();

        ConfigureArbitraryJsonSchemas(document);
        foreach (var name in document.Components.Schemas.Keys.ToArray())
        {
            document.Components.Schemas[name] = NormalizeSchema(document.Components.Schemas[name]);
            if (GetConcreteSchema(document.Components.Schemas[name]) is { Type: JsonSchemaType.Object } component &&
                name != "ProblemDetails" && component.AdditionalProperties is null)
            {
                component.AdditionalPropertiesAllowed = false;
            }
        }

        foreach (var pathItem in document.Paths.Values)
        {
            if (pathItem.Operations is null)
            {
                continue;
            }

            foreach (var operation in pathItem.Operations.Values)
            {
                NormalizeGeneratedOperation(operation);
            }
        }

        var tagRanks = TagOrder
            .Select((tag, index) => (tag, index))
            .ToDictionary(item => item.tag, item => item.index);
        var paths = new OpenApiPaths();
        foreach (var path in document.Paths.OrderBy(item => GetTagRank(item.Value, tagRanks)))
        {
            paths.Add(path.Key, path.Value);
        }

        document.Paths = paths;
    }

    private static int GetTagRank(IOpenApiPathItem path, Dictionary<string, int> tagRanks)
    {
        var tag = path.Operations?.Values
            .SelectMany(operation => operation.Tags ?? Enumerable.Empty<OpenApiTagReference>())
            .Select(reference => reference.Name)
            .FirstOrDefault(name => name is not null);
        return tag is not null && tagRanks.TryGetValue(tag, out var rank) ? rank : int.MaxValue;
    }

    private static void ApplyPrimitiveType(OpenApiSchema schema, Type type, bool required)
    {
        var underlyingType = Nullable.GetUnderlyingType(type);
        var mappedType = (underlyingType ?? type) switch
        {
            Type value when value.IsEnum => JsonSchemaType.String,
            Type value when value == typeof(string) || value == typeof(char) || value == typeof(Guid) ||
                            value == typeof(DateTime) || value == typeof(DateTimeOffset) => JsonSchemaType.String,
            Type value when value == typeof(bool) => JsonSchemaType.Boolean,
            Type value when value == typeof(byte) || value == typeof(sbyte) || value == typeof(short) ||
                            value == typeof(ushort) || value == typeof(int) || value == typeof(uint) ||
                            value == typeof(long) || value == typeof(ulong) => JsonSchemaType.Integer,
            Type value when value == typeof(float) || value == typeof(double) || value == typeof(decimal) =>
                JsonSchemaType.Number,
            _ => (JsonSchemaType?)null,
        };

        if (mappedType is null)
        {
            return;
        }

        var nullable = !required && (underlyingType is not null || schema.Type is { } current && current.HasFlag(JsonSchemaType.Null));
        schema.Type = mappedType | (nullable ? JsonSchemaType.Null : 0);

        if (mappedType is JsonSchemaType.Integer or JsonSchemaType.Number)
        {
            schema.Pattern = null;
        }

        if (required && (underlyingType ?? type) == typeof(string))
        {
            schema.MinLength ??= 1;
        }

    }

    private static bool HasRequiredAttribute(JsonPropertyInfo? property) =>
        property?.AttributeProvider?.IsDefined(typeof(RequiredAttribute), inherit: true) == true;

    private static bool HasRequiredMetadata(
        Microsoft.AspNetCore.Mvc.ApiExplorer.ApiParameterDescription? parameter) =>
        parameter?.ParameterDescriptor is ControllerParameterDescriptor descriptor &&
        (descriptor.ParameterInfo.IsDefined(typeof(RequiredAttribute), inherit: true) ||
         descriptor.ParameterInfo.IsDefined(typeof(BindRequiredAttribute), inherit: true));

    private static void NormalizeOperation(
        OpenApiOperation operation,
        IList<Microsoft.AspNetCore.Mvc.ApiExplorer.ApiParameterDescription> parameters)
    {
        if (operation.Responses is not null)
        {
            foreach (var (statusCode, response) in operation.Responses)
            {
                if (statusCode == "200")
                {
                    response.Description = "Success";
                }
                else if (statusCode == "default" && string.IsNullOrEmpty(response.Description))
                {
                    response.Description = "Error";
                }

                if (response.Content is null)
                {
                    continue;
                }

                foreach (var mediaType in response.Content.Values)
                {
                    if (mediaType.Schema is not null)
                    {
                        mediaType.Schema = NormalizeSchema(mediaType.Schema);
                    }
                }
            }
        }

        if (operation.RequestBody is not OpenApiRequestBody requestBody)
        {
            return;
        }

        var bodyParameter = parameters.FirstOrDefault(parameter => parameter.Source == BindingSource.Body);
        var requestBodyRequired = HasRequiredMetadata(bodyParameter);
        requestBody.Required = requestBodyRequired;
        operation.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        operation.Extensions[RequestBodyRequiredMarker] = new JsonNodeExtension(JsonValue.Create(requestBodyRequired)!);
        if (requestBody.Content is null)
        {
            return;
        }

        foreach (var mediaType in requestBody.Content.Values)
        {
            if (mediaType.Schema is not null)
            {
                mediaType.Schema = NormalizeSchema(mediaType.Schema);
            }
        }
    }

    private static IOpenApiSchema NormalizeSchema(IOpenApiSchema schema)
    {
        if (schema is OpenApiSchemaReference componentReference && componentReference.Target is { } target)
        {
            NormalizeSchema(target);
            return schema;
        }

        if (schema is not OpenApiSchema concrete)
        {
            return schema;
        }

        if (concrete.OneOf is [OpenApiSchema { Type: JsonSchemaType.Null }, var nullableSchema])
        {
            return nullableSchema;
        }

        if (concrete.OneOf is [OpenApiSchemaReference reference])
        {
            return reference;
        }

        if (concrete.Extensions?.Remove(RequiredPropertiesMarker, out var marker) == true &&
            marker is JsonNodeExtension { Node: JsonArray requiredProperties })
        {
            concrete.Required = requiredProperties
                .Select(node => node!.GetValue<string>())
                .ToHashSet();
        }

        if (concrete.Properties is not null)
        {
            foreach (var name in concrete.Properties.Keys.ToArray())
            {
                concrete.Properties[name] = NormalizeSchema(concrete.Properties[name]);
            }
        }

        if (concrete.Items is not null)
        {
            concrete.Items = NormalizeSchema(concrete.Items);
        }

        if (concrete.AdditionalProperties is not null)
        {
            concrete.AdditionalProperties = NormalizeSchema(concrete.AdditionalProperties);
        }

        return concrete;
    }

    private static OpenApiSchema? GetConcreteSchema(IOpenApiSchema schema) => schema switch
    {
        OpenApiSchema concrete => concrete,
        OpenApiSchemaReference { Target: OpenApiSchema target } => target,
        _ => null,
    };

    private static void NormalizeGeneratedOperation(OpenApiOperation operation)
    {
        if (operation.Parameters is not null)
        {
            operation.Parameters = operation.Parameters
                .Where(parameter => parameter is not OpenApiParameter { Name: "api-version" })
                .ToList();

            foreach (var parameter in operation.Parameters.OfType<OpenApiParameter>())
            {
                if (parameter.Schema is OpenApiSchema schema && schema.Type is { } type)
                {
                    schema.Type = type & ~JsonSchemaType.Null;
                    schema.Pattern = null;
                }
            }
        }

        if (operation.RequestBody is OpenApiRequestBody requestBody)
        {
            if (operation.Extensions?.Remove(RequestBodyRequiredMarker, out var marker) == true &&
                marker is JsonNodeExtension extension)
            {
                requestBody.Required = extension.Node.GetValue<bool>();
            }

            if (requestBody.Content is not null)
            {
                foreach (var mediaType in requestBody.Content.Values)
                {
                    if (mediaType.Schema is not null)
                    {
                        mediaType.Schema = NormalizeSchema(mediaType.Schema);
                    }
                }
            }
        }

        if (operation.Responses is null)
        {
            return;
        }

        foreach (var response in operation.Responses.Values)
        {
            if (response.Content is null)
            {
                continue;
            }

            foreach (var mediaType in response.Content.Values)
            {
                if (mediaType.Schema is not null)
                {
                    mediaType.Schema = NormalizeSchema(mediaType.Schema);
                }
            }
        }
    }

    private static void ConfigureArbitraryJsonSchemas(OpenApiDocument document)
    {
        var schemas = document.Components!.Schemas!;
        var hasJsonNode = schemas.ContainsKey("JsonNode");
        if (hasJsonNode || schemas.ContainsKey("JsonNodeOptions"))
        {
            schemas["JsonNodeOptions"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalPropertiesAllowed = false,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["propertyNameCaseInsensitive"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                },
            };
        }

        if (hasJsonNode)
        {
            schemas["JsonNode"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalPropertiesAllowed = false,
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["options"] = new OpenApiSchemaReference("JsonNodeOptions", document),
                    ["parent"] = new OpenApiSchemaReference("JsonNode", document),
                    ["root"] = new OpenApiSchemaReference("JsonNode", document),
                },
            };
        }

        var bulkResponse = schemas.TryGetValue("BulkResponseCreateDto", out var bulkResponseSchema)
            ? GetConcreteSchema(bulkResponseSchema)
            : null;
        if (bulkResponse is not null || schemas.ContainsKey("ResponseDto"))
        {
            schemas["ResponseDto"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalPropertiesAllowed = false,
                Required = new HashSet<string> { "type" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["type"] = new OpenApiSchemaReference("InputType", document),
                    ["value"] = new OpenApiSchema { Type = JsonSchemaType.Null },
                },
            };
        }

        if (bulkResponse is { Properties: not null })
        {
            bulkResponse.Properties["values"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object | JsonSchemaType.Null,
                AdditionalProperties = new OpenApiSchemaReference("ResponseDto", document),
            };
        }

        if (schemas.TryGetValue("ProblemDetails", out var problemDetailsSchema) &&
            GetConcreteSchema(problemDetailsSchema) is { } problemDetails)
        {
            problemDetails.AdditionalProperties = new OpenApiSchema();
        }

        foreach (var schemaName in new[] { "DocMaterialDto", "ICommit" })
        {
            if (schemas.TryGetValue(schemaName, out var candidate) &&
                GetConcreteSchema(candidate) is { Properties: not null } schema)
            {
                var propertyName = schemaName == "DocMaterialDto" ? "baseDoc" : "steps";
                schema.Properties[propertyName] = new OpenApiSchema();
            }
        }

        foreach (var (schemaName, propertyName) in new[]
        {
            ("ExecutionInputDto", "value"),
            ("ExecutionReportDto", "steps"),
            ("FileInfoDto", "name"),
            ("IBreakPoint", "state"),
            ("StepReportDto", "key"),
        })
        {
            if (schemas.TryGetValue(schemaName, out var candidate) &&
                GetConcreteSchema(candidate) is { Properties: not null } schema &&
                schema.Properties[propertyName] is OpenApiSchema property)
            {
                property.Type = (property.Type ?? 0) | JsonSchemaType.Null;
            }
        }

        schemas.Remove("JsonElement");
    }

    private static void ConfigureUpload(OpenApiOperation operation)
    {
        operation.RequestBody = new OpenApiRequestBody
        {
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["application/octet-stream"] = new()
                {
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Format = "binary",
                    },
                },
            },
        };

        operation.Parameters = (operation.Parameters ?? [])
            .Where(parameter => parameter is not OpenApiParameter { Name: var name } ||
                                name is null ||
                                name != "dto" && !UploadHeaders.Contains(name))
            .ToList();

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "Content-Type",
            In = ParameterLocation.Header,
            Required = true,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "Content-Length",
            In = ParameterLocation.Header,
            Required = true,
            Schema = new OpenApiSchema { Type = JsonSchemaType.Integer },
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "x-sw-filename",
            In = ParameterLocation.Header,
            Required = true,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        });
    }

    private static string BuildDescription(ApiVersionDescription apiVersion)
    {
        var text = new StringBuilder("Agile automation platform.");

        if (apiVersion.IsDeprecated)
        {
            text.Append(" This API version has been deprecated.");
        }

        if (apiVersion.SunsetPolicy is not { } policy)
        {
            return text.ToString();
        }

        if (policy.Date is DateTimeOffset date)
        {
            text.Append(" The API will be sunset on ")
                .Append(date.Date.ToShortDateString())
                .Append('.');
        }

        foreach (var link in policy.Links.Where(link => link.Type == "text/html"))
        {
            text.AppendLine().AppendLine();
            if (link.Title.HasValue)
            {
                text.Append(link.Title.Value).Append(": ");
            }

            text.Append(link.LinkTarget.OriginalString);
        }

        return text.ToString();
    }
}

public class StepWiseOpenApiFinalizer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        StepWiseOpenApiTransformer.FinalizeDocument(document);
        return Task.CompletedTask;
    }
}
