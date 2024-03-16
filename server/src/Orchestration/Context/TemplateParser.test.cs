using System.Text.Json;
using System.Text.Json.Nodes;

using FluentAssertions;
using Xunit;


namespace StepWise.Orchestration.Test;


public class TestTemplateParser {

    public TestTemplateParser() {}


    private static void Test(JsonNode? result, JsonNode? expected) {
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };

        Assert.Equal(JsonSerializer.Serialize(result, jsonOpts), JsonSerializer.Serialize(expected, jsonOpts));
    }

    private static void TestRender(JsonObject template, JsonObject? input, JsonObject? context, JsonObject expected) {
        var result = ContextRenderer.Render(template, context, input);
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };

        Assert.Equal(JsonSerializer.Serialize(expected, jsonOpts), JsonSerializer.Serialize(result, jsonOpts));
    }

    [Fact]public void TestParser() {
        var template = new JsonObject {
            ["Password"] = "{{ secrets.Foo }}",
            ["Variable"] = "{{ vars.Bar }}",
        };

        var info = new TemplateParser().Parse(template);
        info.Secrets.Should().BeEquivalentTo(["Foo"]);
        info.Variables.Should().BeEquivalentTo(["Bar"]);
    }
}