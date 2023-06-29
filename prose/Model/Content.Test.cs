// using System.Text.Json;
// using System.Text.Json.Nodes;
// using System.Text;

// using Microsoft.Extensions.Logging;
// using Microsoft.Extensions.Options;

using Xunit;
using Xunit.Abstractions;

using StepWise.Prose.Model;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestPlatform.ObjectModel;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace StepWise.Prose.Model.Test;


// it("accepts empty content for the empty expr", () => valid("", ""))

public class ProseContentTest {
    // private Prose _prose;
    // private JsonElement _testData;

    public ITestOutputHelper Out;

    public ProseContentTest(ITestOutputHelper @out) { Out = @out; }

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

        var schemaJson = """{"nodes":{"doc":{"content":"block+"},"paragraph":{"content":"inline*","group":"block","parseDOM":[{"tag":"p"}]},"blockquote":{"content":"block+","group":"block","defining":true,"parseDOM":[{"tag":"blockquote"}]},"horizontal_rule":{"group":"block","parseDOM":[{"tag":"hr"}]},"heading":{"attrs":{"level":{"default":1}},"content":"inline*","group":"block","defining":true,"parseDOM":[{"tag":"h1","attrs":{"level":1}},{"tag":"h2","attrs":{"level":2}},{"tag":"h3","attrs":{"level":3}},{"tag":"h4","attrs":{"level":4}},{"tag":"h5","attrs":{"level":5}},{"tag":"h6","attrs":{"level":6}}]},"code_block":{"content":"text*","marks":"","group":"block","code":true,"defining":true,"parseDOM":[{"tag":"pre","preserveWhitespace":"full"}]},"text":{"group":"inline"},"image":{"inline":true,"attrs":{"src":{},"alt":{"default":null},"title":{"default":null}},"group":"inline","draggable":true,"parseDOM":[{"tag":"img[src]"}]},"hard_break":{"inline":true,"group":"inline","selectable":false,"parseDOM":[{"tag":"br"}]},"ordered_list":{"attrs":{"order":{"default":1}},"parseDOM":[{"tag":"ol"}],"content":"list_item+","group":"block"},"bullet_list":{"parseDOM":[{"tag":"ul"}],"content":"list_item+","group":"block"},"list_item":{"parseDOM":[{"tag":"li"}],"defining":true,"content":"paragraph block*"}},"marks":{"link":{"attrs":{"href":{},"title":{"default":null}},"inclusive":false,"parseDOM":[{"tag":"a[href]"}]},"em":{"parseDOM":[{"tag":"i"},{"tag":"em"},{"style":"font-style=italic"},{"style":"font-style=normal"}]},"strong":{"parseDOM":[{"tag":"strong"},{"tag":"b"},{"style":"font-weight=400"},{"style":"font-weight"}]},"code":{"parseDOM":[{"tag":"code"}]}}}""";

        var serializeOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        var schemaSpec = JsonSerializer.Deserialize<SchemaSpec>(schemaJson, serializeOptions);


        var schema = new Schema(schemaSpec);

        // var schema = new Schema(new SchemaSpec {
        //     Nodes = new() {
        //         ["doc"] = new() {
        //             Content = "paragraph+"
        //         },
        //         ["paragraph"] = new() {
        //             Content = "text*"
        //         },
        //         ["text"] = new()
        //     },

        //     Marks = new() {

        //     }
        // });

        var res = Valid("", "", schema);
        res = Valid("", "image", schema);
        Out.WriteLine(res.ToString());
    }

    private bool Valid(string expr, string types, Schema schema) {
        var m = ContentMatch.Parse(expr, schema.Nodes);
        var ts = types != string.Empty ? types.Split(" ").Select(t => schema.Nodes.TryGetValue(t, out var type) ? type : null).ToList() : new List<NodeType?>();
        for (var i = 0; m is not null && i < ts.Count; i++) m = m.MatchType(ts[i]!);
        return m is not null && m.ValidEnd;
    }
}