using System.Text.Json;
using System.Text.Json.Nodes;

using FluentAssertions;
using Json.Path;
using Xunit;


namespace StepWise.Orchestration.Test;


public class TestContextRenderer {

    public TestContextRenderer() {}


    private static void Test(JsonNode? result, JsonNode? expected) {
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };

        Assert.Equal(JsonSerializer.Serialize(result, jsonOpts), JsonSerializer.Serialize(expected, jsonOpts));
    }

    [Fact] public void TestRendersInput() {
        var input = new JsonObject {
            ["Http"] = new JsonObject {
                ["Example"] = "https://example.com",
                ["Expected"] = 200
            }
        };

        var template = new JsonObject {
            ["url"] = "$.Example",
            ["code"] = "$.Expected",
            ["tag"] = "foo"
        };

        var renderer = new ContextRenderer {
            InputPath = JsonPath.Parse("$.Http"),
            Parameters = template
        };

        var expected = new JsonObject {
            ["url"] = "https://example.com",
            ["code"] = 200,
            ["tag"] = "foo"
        };

        Test(renderer.RenderInput(input), expected);
    }

    [Fact] public void TestRendersOutput() {
        var input = new JsonObject {
            ["Http"] = new JsonObject {
                ["Example"] = "https://example.com",
                ["Expected"] = 200
            }
        };

        var result = new JsonObject {
            ["output"] = new JsonObject {
                ["code"] = "404",
                ["message"] = "ok"
            }
        };

        var ret = new JsonObject {
            ["status"] = "$.output",
            ["latency"] = 100
        };

        var renderer = new ContextRenderer {
            Return = ret,
            ReturnPath = JsonPath.Parse("$.HttpResponse"),
        };

        var expected = new JsonObject {
            ["Http"] = new JsonObject {
                ["Example"] = "https://example.com",
                ["Expected"] = 200
            },
            ["HttpResponse"] = new JsonObject {
                ["status"] = new JsonObject {
                    ["code"] = "404",
                    ["message"] = "ok"
                },
                ["latency"] = 100
            }
        };

        Test(renderer.RenderOutput(input, result), expected);
    }
}