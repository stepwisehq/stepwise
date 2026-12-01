using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.FileProviders;
using StepWise.Data.Models;
using StepWise.Prose.Model;
using StepWise.Prose.Text.Json;
using Xunit;

namespace StepWise.Documents;

public class DocumentSchemasTests
{
    [Fact]
    public void Constructor_SchemasOutsideWorkingDirectory_LoadsNamedSchemasFromContentRoot()
    {
        var contentRoot = Directory.CreateTempSubdirectory("stepwise-schemas-");
        try
        {
            var schemaDirectory = Directory.CreateDirectory(Path.Combine(contentRoot.FullName, "lib", "schemas"));
            var schemaJson = """
                {"nodes":{"doc":{"content":"paragraph+"},"paragraph":{"content":"text*"},"text":{}}}
                """;
            File.WriteAllText(Path.Combine(schemaDirectory.FullName, "first.json"), schemaJson);
            File.WriteAllText(Path.Combine(schemaDirectory.FullName, "second.json"), schemaJson);
            var schemas = new DocumentSchemas(new TestWebHostEnvironment(contentRoot.FullName));
            var documentJson = JsonSerializer.Deserialize<JsonElement>("""
                {"type":"doc","content":[{"type":"paragraph","content":[{"type":"text","text":"managed document"}]}]}
                """);

            foreach (var name in new[] { "first", "second" })
            {
                var document = Node.FromJSON(schemas[name], NodeDto.FromJson(documentJson));
                document.Check();
                Assert.Equal("managed document", document.TextContent);
            }
        }
        finally
        {
            contentRoot.Delete(recursive: true);
        }
    }

    [Fact]
    public void Serialize_DocumentMaterialWithEntityCommit_PreservesWireShape()
    {
        var steps = JsonSerializer.SerializeToElement(new[] { new { stepType = "replace", from = 1, to = 1 } });
        var material = new DocMaterial
        {
            Schema = "v0",
            Version = 7,
            BaseDoc = JsonSerializer.SerializeToElement(new { type = "doc", content = new[] { new { type = "paragraph" } } }),
            Commits = [new DocCommit { DocId = Guid.NewGuid(), AuthorId = Guid.NewGuid(), Version = 8, Ref = "client-commit", Steps = steps }],
        };

        var actual = JsonSerializer.SerializeToNode(material, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var expected = JsonSerializer.SerializeToNode(new
        {
            schema = "v0",
            version = 7,
            baseDoc = new { type = "doc", content = new[] { new { type = "paragraph" } } },
            commits = new[] { new { version = 8, @ref = "client-commit", steps } },
        });

        Assert.True(JsonNode.DeepEquals(expected, actual), actual?.ToJsonString());
    }

    private class TestWebHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "StepWise.Server.Tests";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
