using System.Text.Json;
using System.Text.Json.Nodes;

using FluentAssertions;
using Xunit;


namespace StepWise.Context.Test;


public class TestContext {

    public TestContext() {}


    private static void TestRender(JsonObject input, JsonObject template, JsonObject expected) {
        var result = ContextUtils.Render(template, input);
        var jsonOpts = new JsonSerializerOptions { WriteIndented = true };

        Assert.Equal(JsonSerializer.Serialize(result, jsonOpts), JsonSerializer.Serialize(expected, jsonOpts));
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

        TestRender(input, template, expected);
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

        TestRender(input, template, expected);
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

        TestRender(input, template, expected);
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

        TestRender(input, template, expected);
    }
}