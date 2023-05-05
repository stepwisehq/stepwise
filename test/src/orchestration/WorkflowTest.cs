using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;
using FluentAssertions;
using NuGet.Protocol;
using StepWise.Server.Orchestration;

namespace test;

public class WorkflowTest
{
    public ITestOutputHelper Out;

    public WorkflowTest(ITestOutputHelper @out) { Out = @out; }

    public static string Json = """
        {
            "StartAt": "Foo1",
            "States": {
                "Foo1": {
                    "Type": "Pass",
                    "Next": null,
                    "Prompts": {
                      "SomeBool" : {
                        "Type" : "Boolean",
                        "Default" : true
                      },
                      "SomeText" : {
                        "Type" : "Text",
                        "Label": "Enter some text pls!",
                        "Default" : "Hello World!!"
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

        var def = (IPrompt<string?>)workflow.States["Foo1"].Prompts["SomeText"];
        Out.WriteLine(def.Default);
    }

    [Fact]
    public void WorkflowSerializationRoundTrip() {
        var definition = new WorkflowDefinition() {
            StartAt = "Foo1",
            States = {
                ["Foo1"] = new PassState {
                    Id = Guid.Parse("13218c53-460b-44fd-8322-a51965cd1f40"),
                    Next = "Foo2",
                    Prompts = {
                        ["Text"] = new TextPrompt {},
                        ["Bool"] = new BooleanPrompt {},
                        ["Approval"] = new ApprovalPrompt {}
                    }
                },
                ["Foo2"] = new PromptState {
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