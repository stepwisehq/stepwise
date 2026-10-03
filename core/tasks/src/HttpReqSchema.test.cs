using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using Xunit;
using Xunit.Abstractions;

namespace StepWise.Orchestration.Tasks;

public class HttpReqSchemaTests(ITestOutputHelper output) {
    [Fact]
    public void Schema_HttpRequestParameters_PreservesEditorContract() {
        var actual = HttpReqParams.Schema();
        output.WriteLine(actual.ToJsonString(new() { WriteIndented = true }));
        using var fixture = typeof(HttpReqSchemaTests).Assembly.GetManifestResourceStream("HttpReq.schema.json")!;
        var expected = JsonNode.Parse(fixture);
        Assert.True(JsonNode.DeepEquals(expected, actual));
    }

    [Fact]
    public async Task Activate_HttpRequestPlugin_RegistersSerializableSchemaAndCreatesTask() {
        var registry = new TaskRegistry();
        new HttpReqPlugin().Activate(new PluginHost(registry));
        var task = Assert.Single(await registry.ListTasksAsync());
        Assert.Equal("HttpReq", task.Name);
        Assert.True(JsonNode.DeepEquals(HttpReqParams.Schema(), JsonNode.Parse(task.PropSchema!.ToJsonString())));
    }

    [Fact]
    public void Deserialize_SavedHttpRequestParameters_PreservesValuesAndDefaults() {
        var data = JsonNode.Parse("""
            {"method":"POST","url":"https://example.com","captureBody":true,
             "headers":{"Accept":["application/json","text/plain"]}}
            """);
        var actual = JsonSerializer.Deserialize<HttpReqParams>(data, JsonOptions.Default)!;
        Assert.Equal(HttpReqMethod.POST, actual.Method);
        Assert.Equal("https://example.com", actual.Url);
        Assert.True(actual.CaptureBody);
        Assert.False(actual.CaptureData);
        Assert.Equal(["application/json", "text/plain"], actual.Headers["Accept"]);
        var withoutHeaders = JsonSerializer.Deserialize<HttpReqParams>("""{"method":"GET","url":"https://example.com"}""", JsonOptions.Default)!;
        Assert.Empty(withoutHeaders.Headers);
    }
    [Theory]
    [InlineData("{}")]
    [InlineData("{\"method\":\"GET\"}")]
    [InlineData("{\"url\":\"$.Target\"}")]
    [InlineData("{\"method\":null,\"url\":\"$.Target\"}")]
    public void Deserialize_MissingRequiredValuesOrNullMethod_Throws(string json) {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<HttpReqParams>(json, JsonOptions.Default));
    }

    [Fact]
    public void Deserialize_ExplicitNullUrl_RetainsExistingSerializerBehavior() {
        var parameters = JsonSerializer.Deserialize<HttpReqParams>("""{"method":"GET","url":null}""", JsonOptions.Default)!;
        Assert.Null(parameters.Url);
        Assert.Equal("string", HttpReqParams.Schema()["properties"]!["url"]!["type"]!.GetValue<string>());
    }

    [Fact]
    public void Export_NullableOutputProperties_PreservesExplicitNullability() {
        var schema = JsonOptions.Default.GetJsonSchemaAsNode(typeof(HttpReqOutput), new() {
            TreatNullObliviousAsNonNullable = true
        });
        var expected = JsonSerializer.SerializeToNode(new[] { "string", "null" });
        Assert.True(JsonNode.DeepEquals(expected, schema["properties"]!["responseBody"]!["type"]));
        Assert.Equal("object", schema["type"]!.GetValue<string>());
    }

    [Fact]
    public void Export_RepeatedNestedType_UsesRootRelativePropertyReference() {
        var schema = JsonOptions.Default.GetJsonSchemaAsNode(typeof(RepeatedHeaders), new() {
            TreatNullObliviousAsNonNullable = true
        });
        var expected = JsonSerializer.SerializeToNode(new {
            type = "object",
            properties = new {
                first = new { type = "array", items = new { type = "object", properties = new { value = new { type = "string" } } } },
                second = new { type = "array", items = new Dictionary<string, string> { ["$ref"] = "#/properties/first/items" } }
            }
        });
        output.WriteLine(schema.ToJsonString(new() { WriteIndented = true }));
        Assert.True(JsonNode.DeepEquals(expected, schema));
    }

    public class Header {
        public string Value { get; init; } = "";
    }

    public class RepeatedHeaders {
        public List<Header> First { get; init; } = [];
        public List<Header> Second { get; init; } = [];
    }

}
