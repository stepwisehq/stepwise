using System.Text.Json;
using System.Text.Json.Nodes;
using System.Reflection;

using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;
using Microsoft.ClearScript;
using Microsoft.Extensions.FileProviders;


namespace StepWise.Prose;

public class Prose: IDisposable {
    readonly V8ScriptEngine
    Engine;

    readonly string
    Source;

    private readonly Func<int, JsonNode, JsonNode, JsonNode, JsonNode, string>
    _mapCommit;

    private readonly Func<bool>
    _callSync;

    public Prose() {
        Engine = new V8ScriptEngine(
            V8ScriptEngineFlags.EnableTaskPromiseConversion |
            // V8ScriptEngineFlags.EnableDebugging |
            // V8ScriptEngineFlags.AwaitDebuggerAndPauseOnStart |
            V8ScriptEngineFlags.EnableDynamicModuleImports);

        var embeddedProvider = new EmbeddedFileProvider(Assembly.GetExecutingAssembly());
        var fileInfo = embeddedProvider.GetFileInfo("dist/bundle.js");

        if (fileInfo.Exists) {
            Console.WriteLine("Found bundle in assembly");
            using var reader = fileInfo.CreateReadStream();
            // Dumps the bundled JS code
            Source = new StreamReader(reader).ReadToEnd();
        } else {
            throw new Exception("Source not found!");
        }

        Engine.Execute(Source);

        dynamic foo = Engine.Evaluate("prose.mapCommit");
        _mapCommit = (int version, JsonNode schema, JsonNode doc, JsonNode commits, JsonNode commit) => {
            var req = new {
                version,
                schema,
                doc,
                commits,
                commit
            };

            try {
                return foo(JsonSerializer.Serialize(req));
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
    }

    public JsonNode MapCommit(
        int version,
        JsonNode schema,
        JsonNode doc,
        JsonNode commits,
        JsonNode commit
        ) {

        var result = _mapCommit(version, schema, doc, commits, commit);

        if (result is null) { throw new Exception("Result is null"); }

        var ret = JsonObject.Parse(result);

        if (ret is null) { throw new Exception("Unable to parse v8 return value"); }

        return ret;
    }

    public bool CallSync() {
        // return _callSync();
        return (bool)Engine.Evaluate("prose.callSync()");
    }

    public void Dispose() {
        Engine.Dispose();
    }
}