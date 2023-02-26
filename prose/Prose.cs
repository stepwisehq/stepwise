using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using System.Reflection;

using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;
using Microsoft.ClearScript;
using Microsoft.Extensions.FileProviders;

using JavaScriptEngineSwitcher.Core;
using JavaScriptEngineSwitcher.V8;
using JavaScriptEngineSwitcher.Jint;

using Jint;

namespace StepWise.Prose;

public record DocMaterial {
    required public JsonElement
    BaseDoc { get; init; }
    required public List<Commit>
    Commits { get; init; }
}

public record Commit {
    required public int
    Version { get; init; }
    required public string
    Ref { get; init; }
    required public JsonElement
    Steps { get; init; }
}

public record MapCommitDto {
    required public int
    Version { get; init; }
    required public string
    Schema { get; init; }
    required public DocMaterial
    DocMaterial { get; init; }
    required public List<Commit>
    Commits { get; init; }
    required public Commit
    Commit { get; init; }
}

public record RegisterSchemaDto {
    required public string
    SchemaName { get; init; }
    required public JsonElement
    Schema { get; init; }
}

public class Prose: IDisposable {
    readonly V8ScriptEngine
    Engine;

    readonly string
    Source;

    public readonly JsonElement
    TestSchema;

    public readonly Func<string, string>
    _mapCommit;

    public readonly Action<string>
    _registerSchema;


    public static JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public Prose() {
        /** Engine switcher */
        // IJsEngineSwitcher engineSwitcher = JsEngineSwitcher.Current;
        // engineSwitcher.EngineFactories.AddV8().AddJint();
        // engineSwitcher.DefaultEngineName = JintJsEngine.EngineName;
        // IJsEngine Engine = JsEngineSwitcher.Current.CreateDefaultEngine();

        /** Jint */
        // Engine = new Engine();
        // Engine.SetValue("console", new { log = new Action<object>(Console.WriteLine)});

        // Console.WriteLine(Engine.Version);

        /** ClearScript V8 */
        Engine = new V8ScriptEngine(
            V8ScriptEngineFlags.EnableTaskPromiseConversion
            | V8ScriptEngineFlags.DisableGlobalMembers
            // | V8ScriptEngineFlags.EnableDebugging
            // | V8ScriptEngineFlags.AwaitDebuggerAndPauseOnStart
            );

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

        var registerSchema = (ScriptObject)Engine.Evaluate("prose.registerSchema");
        _registerSchema = (string req) => registerSchema.InvokeAsFunction(req);

        RegisterSchema(new RegisterSchemaDto{ SchemaName = "test", Schema = TestSchema});
    }

    public Commit MapCommit(MapCommitDto dto) {
        try {
            var dtoString = JsonSerializer.Serialize(dto, JsonOptions);
            var resString = _mapCommit(dtoString);

            var ret = JsonSerializer.Deserialize<Commit>(resString, JsonOptions);
            if (ret is null) { throw new Exception("Unable to parse v8 return value"); }

            return ret;
        } catch (Exception ex) {
            if (ex is IScriptEngineException scriptException) {
                Console.WriteLine(scriptException.ErrorDetails);
            }
            throw;
        }
    }

    public void RegisterSchema(RegisterSchemaDto dto) {
        var req = JsonSerializer.Serialize(dto, JsonOptions);
        _registerSchema(req);
    }

    public void Dispose() {
        Engine.Dispose();
    }
}