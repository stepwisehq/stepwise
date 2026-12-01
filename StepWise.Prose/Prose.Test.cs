// using System.Text.Json;
// using System.Text.Json.Nodes;
// using System.Text;

// using Microsoft.Extensions.Logging;
// using Microsoft.Extensions.Options;

// using Microsoft.ClearScript.V8;

// using Xunit;
// using BenchmarkDotNet.Attributes;

// namespace StepWise.Prose;


// public class ProseTest: IDisposable {
//     private Prose _prose;
//     private JsonElement _testData;

//     public ProseTest() {
//         Console.OutputEncoding = System.Text.Encoding.UTF8;
//         Console.WriteLine("Construct!!!!");
//         using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
//         _prose = new Prose(Options.Create(new ProseOptions {V8ScriptEngineFlags = V8ScriptEngineFlags.EnableDebugging}), loggerFactory.CreateLogger<Prose>());
//         using var doc = JsonDocument.Parse(File.ReadAllText("test.json", Encoding.UTF8));
//         _testData = doc.RootElement.Clone();
//     }

//     [Fact]
//     // [Benchmark]
//     public void Test1() {
//         var doc = _testData.GetProperty("history")[0];
//         var commits = new List<Commit>();
//         var commit = _testData.GetProperty("history")[1].Deserialize<Commit>(Prose.JsonOptions);

//         var res = _prose.MapCommit(new MapCommitDto {
//             Version = 0,
//             Schema = "test",
//             DocMaterial = new DocMaterial {
//                 Commits = commits,
//                 BaseDoc = doc
//             },
//             Commits = commits,
//             Commit = commit
//         });
//         Console.WriteLine(res);
//     }

//     [Fact]
//     public void TestEcho() {
//         var res = _prose.Echo("Hellow World!");
//         Console.WriteLine(res);
//     }
    
//     public void Dispose() {
//         _prose.Dispose();
//     }
// }