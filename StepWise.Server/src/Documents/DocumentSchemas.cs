using System.Text.Json;
using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;

namespace StepWise.Documents;

public class DocumentSchemas
{
    private readonly Dictionary<string, Schema> _schemas;

    public DocumentSchemas(IWebHostEnvironment environment)
    {
        var directory = Path.Combine(environment.ContentRootPath, "lib", "schemas");
        _schemas = Directory.GetFiles(directory).ToDictionary(
            path => Path.GetFileNameWithoutExtension(path),
            path => new Schema(JsonSerializer.Deserialize<SchemaSpec>(
                File.ReadAllText(path), ProseJson.JsonOptions)!));
    }

    public Schema this[string schemaName] => _schemas[schemaName];
}
