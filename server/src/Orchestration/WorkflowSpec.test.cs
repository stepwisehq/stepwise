using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;
using StepWise.Prose.Model;


namespace StepWise.Orchestration.Test;

public class WorkflowTest
{
    public ITestOutputHelper Out;

    public WorkflowTest(ITestOutputHelper @out) { Out = @out; }

    public static string Json = """
        {
            "startAt": "Foo1",
            "steps": {
                "Foo1": {
                    "type": "Input",
                    "next": null,
                    "review": {
                        "Users": ["foo@bar.com"]
                    },
                    "inputs": {
                      "SomeBool" : {
                        "type" : "Boolean",
                        "default" : true
                      },
                      "SomeText" : {
                        "type" : "Text",
                        "label": "Enter some text pls!",
                        "default" : "Hello World!!"
                      }
                    }
                }
            }
        }
     """;

    [Fact]
    public void WorkflowDeserializesFromJson() {
        var workflow = WorkflowSpec.FromJson(Json);

        Out.WriteLine(workflow.Dump());
    }

    [Fact]
    public void WorkflowSerializationRoundTrip() {
        var definition = new WorkflowSpec() {
            StartAt = "Foo1",
            Steps = [
                new InputStepSpec {
                    Name = "Foo1",
                    Next = "Foo2",
                    Inputs = [
                        new TextInputSpec { Name = "Text" },
                        new BooleanInputSpec { Name = "Bool" },
                    ]
                },
                new InputStepSpec {
                    Name = "Foo2",
                    End = true
                }
            ],
        };

        var json = definition.ToJson();
        Out.WriteLine(json);
        var deserialized = WorkflowSpec.FromJson(json);
        Out.WriteLine(deserialized.Dump());
    }

    [Fact]
    public void WorkflowInfoListsUsersAndGroups() {
        var definition = new WorkflowSpec() {
            StartAt = "Foo1",
            Steps = [
                new InputStepSpec {
                    Name = "Foo1",
                    Next = "Foo2",
                    Review = new ReviewSpec {
                        Users = ["foo@bar.com"]
                    },
                },
                new InputStepSpec {
                    Name = "Foo2",
                    End = true
                }
            ],
        };

        var info = definition.Info();

        info.Users.Should().Contain("foo@bar.com");
    }

    [Fact]
    public void WorkflowValidation() {
        var workflow = WorkflowSpec.FromJson(Json);
        Out.WriteLine(workflow.Dump());

        var validator = new WorkflowDefinitionValidator();
        var res = validator.Validate(workflow);
        Out.WriteLine(res.Dump());
    }
}