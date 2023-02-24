using System.Text.Json.Nodes;
using System.IO;
using System.Text;

using Xunit;
using BenchmarkDotNet.Attributes;

namespace StepWise.Prose;


public class ProseTest: IDisposable {
    private Prose _prose;
    private JsonNode? _testData;

    public ProseTest() {
        _prose = new Prose();
        _testData = JsonNode.Parse(File.ReadAllText("test.json", Encoding.UTF8));
    }

    [Fact]
    [Benchmark]
    public void Test1() {
        if (_testData is null) { throw new Exception("Oops");}

        var schema = _testData["schema"];
        var doc = _testData["history"][0];
        var commits = JsonNode.Parse("[]");
        var commit = _testData["history"][1];

        var res = _prose.MapCommit(0, schema, doc, commits, commit);
    }

    [Fact]
    [Benchmark]
    public void TestCallSync() {
        _prose.CallSync();
    }
    
    public void Dispose() {
        _prose.Dispose();
    }
}