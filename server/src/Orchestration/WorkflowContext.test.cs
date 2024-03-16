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

    private static void TestRender(JsonObject template, JsonObject? input, JsonObject? context, JsonObject expected) {
        var result = ContextRenderer.Render(template, context, input);
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };

        Assert.Equal(JsonSerializer.Serialize(expected, jsonOpts), JsonSerializer.Serialize(result, jsonOpts));
    }

    private RunContextSet Context { get => new() {
        Secrets = new() {["password"] = "SuperSecret"}
    };}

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
            ["tag"] = "foo",
            ["password"] = "{{ secrets.password }}"
        };

        var renderer = new StepRenderer {
            InputPath = JsonPath.Parse("$.Http"),
            Parameters = template
        };

        var expected = new JsonObject {
            ["url"] = "https://example.com",
            ["code"] = 200,
            ["tag"] = "foo",
            ["password"] = "SuperSecret"
        };

        Test(renderer.RenderInput(input, Context), expected);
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

        var renderer = new StepRenderer {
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

        Test(renderer.RenderOutput(input, result, new()), expected);
    }

    [Fact] public void TestContextBasic() {
        var input = new JsonObject {
            ["Example"] = "https://example.com",
            ["Expected"] = 200
        };

        var template = new JsonObject {
            ["url"] = "$.Example",
            ["code"] = "$.Expected",
            ["tag"] = "foo"
        };

        var expected = new JsonObject {
            ["url"] = "https://example.com",
            ["code"] = 200,
            ["tag"] = "foo"
        };

        TestRender(template, input, null, expected);
    }

    [Fact] public void TestSelectingArray() {
        var input = new JsonObject {
            ["Contacts"] = new JsonArray {
                "foo@bar.com",
                "fizz@buzz.com"
            }
        };

        var template = new JsonObject {
            ["emails"] = "$.Contacts",
        };

        var expected = new JsonObject {
            ["emails"] = new JsonArray {
                "foo@bar.com",
                "fizz@buzz.com"
            }
        };

        TestRender(template, input, null, expected);
    }

    [Fact] public void TestPickingFromArray() {
        var input = new JsonObject {
            ["Contacts"] = new JsonArray {
                "foo@bar.com",
                "fizz@buzz.com"
            }
        };

        var template = new JsonObject {
            ["email"] = "$.Contacts[0]",
        };

        var expected = new JsonObject {
            ["email"] = "foo@bar.com"
        };

        TestRender(template, input, null, expected);
    }

    [Fact] public void TestSelectingObject() {
        var input = new JsonObject {
            ["Contacts"] = new JsonArray {
                new JsonObject {
                    ["email"] = "foo@bar.com"
                },
                new JsonObject {
                    ["email"] = "fizz@buzz.com"
                }
            }
        };

        var template = new JsonObject {
            ["email"] = "$.Contacts[1]",
        };

        var expected = new JsonObject {
            ["email"] = new JsonObject {
                ["email"] = "fizz@buzz.com"
            }
        };

        TestRender(template, input, null, expected);
    }

    [Fact]public void TestRenderFluid() {
        var context = new JsonObject {
            ["Contacts"] = new JsonArray {
                new JsonObject {
                    ["email"] = "foo@bar.com"
                },
                new JsonObject {
                    ["email"] = "fizz@buzz.com"
                }
            }
        };

        var template = new JsonObject {
            ["email1"] = "{{ Contacts[0].email }}",
        };

        var expected = new JsonObject {
            ["email1"] = "foo@bar.com"
        };

        TestRender(template, null, context, expected);
    }

    [Fact]public void TestParser() {
        var template = new JsonObject {
            ["Password"] = "{{ secrets.Foo }}"
        };

        var secrets = new TemplateParser().Parse(template);
        secrets.Should().BeEquivalentTo(["Foo"]);
    }
}