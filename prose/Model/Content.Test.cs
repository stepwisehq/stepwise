// using System.Text.Json;
// using System.Text.Json.Nodes;
// using System.Text;

// using Microsoft.Extensions.Logging;
// using Microsoft.Extensions.Options;

using Xunit;

using StepWise.Prose.Model;
using System.Text.RegularExpressions;

namespace StepWise.Prose.Model.Test;


// it("accepts empty content for the empty expr", () => valid("", ""))

public class ProseContentTest {
    // private Prose _prose;
    // private JsonElement _testData;

    public ProseContentTest() {

    }

    // public ProseTest() {
    //     Console.OutputEncoding = System.Text.Encoding.UTF8;
    //     Console.WriteLine("Construct!!!!");
    //     using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
    //     _prose = new Prose(Options.Create(new ProseOptions {V8ScriptEngineFlags = V8ScriptEngineFlags.EnableDebugging}), loggerFactory.CreateLogger<Prose>());
    //     using var doc = JsonDocument.Parse(File.ReadAllText("test.json", Encoding.UTF8));
    //     _testData = doc.RootElement.Clone();
    // }

    [Fact]
    // [Benchmark]
    public void Test1() {

        var schema = new Schema(new SchemaSpec {
            Nodes = new() {
                ["doc"] = new() {
                    Content = "paragraph+"
                },
                ["paragraph"] = new() {
                    Content = "text*"
                },
                ["text"] = new()
            },

            Marks = new() {

            }
        });

        var node = schema.Node("paragraph");


    }
}