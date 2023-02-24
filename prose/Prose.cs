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
    required public JsonNode
    BaseDoc { get; init; }
    
    required public JsonNode
    Commits { get; init; }
}

public class Prose: IDisposable {
    readonly V8ScriptEngine
    Engine;

    readonly string
    Source;

    public readonly JsonNode
    Schema;

    private readonly Func<int, JsonNode, DocMaterial, JsonNode, JsonNode, string>
    _mapCommit;

    private readonly Func<bool>
    _callSync;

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
            | V8ScriptEngineFlags.EnableDebugging
            | V8ScriptEngineFlags.AwaitDebuggerAndPauseOnStart
            );

        var embeddedProvider = new EmbeddedFileProvider(Assembly.GetExecutingAssembly());
        var fileInfo = embeddedProvider.GetFileInfo("dist/bundle.js");
        var fileInfoSchema = embeddedProvider.GetFileInfo("lib/schema.json");

        if (!fileInfo.Exists) { throw new Exception("Source not found!!"); }
        if (!fileInfoSchema.Exists) { throw new Exception("Default schema not found!!"); }

        Console.WriteLine("Found bundle in assembly");
        using var reader = fileInfo.CreateReadStream();
        // Dumps the bundled JS code
        Source = new StreamReader(reader).ReadToEnd();

        using var schemaReader = fileInfoSchema.CreateReadStream();
        var maybeNode = JsonNode.Parse(new StreamReader(schemaReader).ReadToEnd());

        if (maybeNode is null) { throw new Exception("Could not parse schema!"); }

        Schema = maybeNode;

        Engine.Execute(Source);

        dynamic foo = Engine.Evaluate("prose.mapCommit");
        _mapCommit = (int version, JsonNode schema, DocMaterial docMaterial, JsonNode commits, JsonNode commit) => {
            var req = new {
                version,
                schema,
                docMaterial,
                commits,
                commit
            };

            try {
                return (string)foo(JsonSerializer.Serialize(req, JsonOptions));
            } catch (Exception exception) {
                var scriptException = exception as IScriptEngineException;
                if (scriptException != null)
                {
                    Console.WriteLine(scriptException.ErrorDetails);
                }
                throw exception;
            }
        };

        dynamic callSync = Engine.Evaluate("prose.callSync");
        _callSync = () => callSync();
        // _callSync = () => (bool)Engine.Evaluate("prose.callSync()");
    }

    public JsonNode MapCommit(
        int version,
        JsonNode schema,
        DocMaterial docMaterial,
        JsonNode commits,
        JsonNode commit
        ) {

        var result = _mapCommit(version, schema, docMaterial, commits, commit);

        if (result is null) { throw new Exception("Result is null"); }

        Console.WriteLine(result);

        var ret = JsonObject.Parse(result);

        if (ret is null) { throw new Exception("Unable to parse v8 return value"); }

        return ret;
    }

    public bool CallSync() {
        return _callSync();
        // return (bool)Engine.Evaluate("prose.callSync()");
    }

    public void Dispose() {
        Engine.Dispose();
    }
}