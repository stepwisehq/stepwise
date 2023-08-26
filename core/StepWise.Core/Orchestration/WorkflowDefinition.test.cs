using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;


namespace StepWise.Orchestration.Test;

public class WorkflowTest
{
    public ITestOutputHelper Out;

    public WorkflowTest(ITestOutputHelper @out) { Out = @out; }

    public static string Json = """
        {
            "startAt": "Foo1",
            "states": {
                "Foo1": {
                    "type": "Prompt",
                    "next": null,
                    "prompts": {
                      "SomeBool" : {
                        "type" : "Boolean",
                        "default" : true
                      },
                      "SomeText" : {
                        "type" : "Text",
                        "label": "Enter some text pls!",
                        "default" : "Hello World!!"
                      },
                      "SomeApproval" : {
                        "type" : "Approval",
                        "label": "Enter some text pls!"
                      }
                    }
                }
            }
        }
     """;

    [Fact]
    public void WorkflowDeserializesFromJson() {
        var workflow = WorkflowDefinition.FromJson(Json);

        Out.WriteLine(workflow.Dump());

        var foo = (PromptStep)workflow.States["Foo1"];
        var def = (IPrompt<string?>)foo.Prompts["SomeText"];
        Out.WriteLine(def.Default);
    }

    [Fact]
    public void WorkflowSerializationRoundTrip() {
        var definition = new WorkflowDefinition() {
            StartAt = "Foo1",
            States = {
                ["Foo1"] = new PromptStep {
                    Id = Guid.Parse("13218c53-460b-44fd-8322-a51965cd1f40"),
                    Next = "Foo2",
                    Prompts = {
                        ["Text"] = new TextPrompt {},
                        ["Bool"] = new BooleanPrompt {},
                        ["Approval"] = new ApprovalPrompt {}
                    }
                },
                ["Foo2"] = new PromptStep {
                    End = true
                }
            },
        };

        var json = definition.ToJson();
        Out.WriteLine(json);
        var deserialized = WorkflowDefinition.FromJson(json);
        deserialized.States["Foo1"]?.Id.Should().Be(Guid.Parse("13218c53-460b-44fd-8322-a51965cd1f40"));
        Out.WriteLine(deserialized.Dump());
    }

    [Fact]
    public void WorkflowValidation() {
        var workflow = WorkflowDefinition.FromJson(Json);
        Out.WriteLine(workflow.Dump());

        var validator = new WorkflowDefinitionValidator();
        var res = validator.Validate(workflow);
        Out.WriteLine(res.Dump());
    }
}