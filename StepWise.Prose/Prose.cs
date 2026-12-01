using System.Text.Json;
using System.Text.Encodings.Web;
using System.Reflection;

using Microsoft.ClearScript.V8;
using Microsoft.ClearScript;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

using StepWise.Prose.Text.Json;
using StepWise.Prose.Model;
using System.ComponentModel.DataAnnotations;

namespace StepWise.Prose;

public record DocMaterial {
    required public string
    Schema { get; init; }
    required public int
    Version { get; init; }
    required public JsonElement
    BaseDoc { get; init; }
    required public List<ICommit>
    Commits { get; init; }
}

public interface ICommit
{
    [Required]int Version { get; init; }
    [Required]string Ref { get; init; }
    [Required]JsonElement Steps { get; init; }
}

public record Commit : ICommit
{
    required public int
    Version { get; init; }
    required public string
    Ref { get; init; }
    required public JsonElement
    Steps { get; init; }
}

public record SnapshotDto {
    required public DocMaterial
    DocMaterial { get; init; }
}

public record SnapshotRequest {
    required public string
    Schema { get; init; }
    required public DocMaterial
    DocMaterial { get; init; }
}

public record MapCommitRequest {
    required public int
    Version { get; init; }
    required public DocMaterial
    DocMaterial { get; init; }
    required public List<Commit>
    Commits { get; init; }
    required public Commit
    Commit { get; init; }
    public bool
    ReturnNewDoc { get; init; } = false;
}

public record MapCommitResponse(
    Commit Commit,
    DocMaterial? DocMaterial
);

public record MapCommitWithSnapshotResult {
    required public Commit
    Commit { get; init; }
    required public DocMaterial
    DocMaterial { get; init; }
}

public record RegisterSchemaRequest {
    required public string
    SchemaName { get; init; }
    required public JsonElement
    Schema { get; init; }
}

public record ProseOptions {
    public string
    SchemaDir { get; set; } = string.Empty;
    public V8ScriptEngineFlags
    V8ScriptEngineFlags { get; set; }
}

public class ProseMirror: IDisposable {
    private readonly ProseOptions _options;
    private readonly ILogger _logger;

    readonly V8ScriptEngine
    Engine;

    readonly string
    Source;

    public readonly JsonElement
    TestSchema;

    public readonly Dictionary<string, Schema> Schemas = new();

    public readonly Func<string, string>
    _mapCommit;

    public readonly Func<string, string>
    _snapshot;

    public readonly Action<string>
    _registerSchema;

    private readonly Func<string, string>
    _echo;


    public static JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ProseMirror(IOptions<ProseOptions> options, ILogger<ProseMirror> logger) {
        _options = options.Value;
        _logger = logger;

        /** ClearScript V8 */
        Engine = new V8ScriptEngine(
            V8ScriptEngineFlags.EnableTaskPromiseConversion
            | V8ScriptEngineFlags.DisableGlobalMembers
            | _options.V8ScriptEngineFlags);

        var embeddedProvider = new EmbeddedFileProvider(Assembly.GetExecutingAssembly());
        var fileInfo = embeddedProvider.GetFileInfo("dist/bundle.js");
        var fileInfoSchema = embeddedProvider.GetFileInfo("lib/schema.json");

        if (!fileInfo.Exists) { throw new Exception("Source not found!!"); }
        if (!fileInfoSchema.Exists) { throw new Exception("Default schema not found!!"); }

        using var reader = fileInfo.CreateReadStream();
        Source = new StreamReader(reader).ReadToEnd();

        using var schemaReader = fileInfoSchema.CreateReadStream();
        using var jsonDoc = JsonDocument.Parse(new StreamReader(schemaReader).ReadToEnd());
        TestSchema = jsonDoc.RootElement.Clone();

        Engine.Execute(Source);

        var mapCommit = (ScriptObject)Engine.Evaluate("prose.mapCommit");
        _mapCommit = (string req) => (string)mapCommit.InvokeAsFunction(req);

        var snapshot = (ScriptObject)Engine.Evaluate("prose.snapshot");
        _snapshot = (string req) => (string)snapshot.InvokeAsFunction(req);

        var registerSchema = (ScriptObject)Engine.Evaluate("prose.registerSchema");
        _registerSchema = (string req) => registerSchema.InvokeAsFunction(req);

        var echo = (ScriptObject)Engine.Evaluate("prose.echo");
        _echo = (string message) => (string)echo.InvokeAsFunction(message);

        RegisterSchema(new RegisterSchemaRequest{ SchemaName = "test", Schema = TestSchema});

        LoadSchemas();
    }

    private void LoadSchemas() {
        if (_options.SchemaDir == string.Empty) return;

        var schemaDir = new DirectoryInfo(_options.SchemaDir);

        foreach (var schemaFile in schemaDir.GetFiles()) {
            var schemaName = Path.GetFileNameWithoutExtension(schemaFile.Name);
            _logger.LogInformation("Loading schema {name}", schemaName);
            var schemaText = File.ReadAllText(schemaFile.FullName);
            var schemaElement = JsonSerializer.Deserialize<JsonElement>(schemaText);
            var schemaSpec = JsonSerializer.Deserialize<SchemaSpec>(schemaElement, ProseJson.JsonOptions)!;
            Schemas[schemaName] = new Schema(schemaSpec);
            RegisterSchema(new RegisterSchemaRequest {
                SchemaName = schemaName,
                Schema = schemaElement}
            );
        }
    }

    public MapCommitResponse MapCommit(MapCommitRequest dto) {
        try {
            var dtoString = JsonSerializer.Serialize(dto, JsonOptions);
            var resString = _mapCommit(dtoString);

            var ret = JsonSerializer.Deserialize<MapCommitResponse>(resString, JsonOptions);
            if (ret is null) { throw new Exception("Unable to parse v8 return value!"); }

            return ret;
        } catch (Exception ex) {
            Console.WriteLine("OOPs");
            if (ex is IScriptEngineException scriptException) {
                Console.WriteLine(scriptException.ErrorDetails);
            }
            throw;
        }
    }

    public DocMaterial Snapshot(SnapshotRequest dto) {
        var dtoString = JsonSerializer.Serialize(dto, JsonOptions);
        var resString = _snapshot(dtoString);

        var ret = JsonSerializer.Deserialize<DocMaterial>(resString, JsonOptions);
        if (ret is null) { throw new Exception("Unable to parse v8 return value!"); }

        return ret;
    }

    public void RegisterSchema(RegisterSchemaRequest dto) {
        var req = JsonSerializer.Serialize(dto, JsonOptions);
        _registerSchema(req);
    }

    public JsonElement Echo(string message) {
        var res = _echo(message);
        return JsonSerializer.Deserialize<JsonElement>(res);
    }

    public void Dispose() {
        GC.SuppressFinalize(this);
        Engine.Dispose();
    }
}

class ProseException: Exception {}