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
            "steps": {
                "Foo1": {
                    "type": "Input",
                    "next": null,
                    "inputs": {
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
        var workflow = WorkflowSpec.FromJson(Json);

        Out.WriteLine(workflow.Dump());

        var foo = (InputStepSpec)workflow.Steps["Foo1"];
        var def = (IInput<string?>)foo.Inputs["SomeText"];
        Out.WriteLine(def.Default);
    }

    [Fact]
    public void WorkflowSerializationRoundTrip() {
        var definition = new WorkflowSpec() {
            StartAt = "Foo1",
            Steps = {
                ["Foo1"] = new InputStepSpec {
                    Id = Guid.Parse("13218c53-460b-44fd-8322-a51965cd1f40"),
                    Next = "Foo2",
                    Inputs = {
                        ["Text"] = new TextInputSpec {},
                        ["Bool"] = new BooleanInputSpec {},
                        ["Approval"] = new ApprovalInputSpec {}
                    }
                },
                ["Foo2"] = new InputStepSpec {
                    End = true
                }
            },
        };

        var json = definition.ToJson();
        Out.WriteLine(json);
        var deserialized = WorkflowSpec.FromJson(json);
        deserialized.Steps["Foo1"]?.Id.Should().Be(Guid.Parse("13218c53-460b-44fd-8322-a51965cd1f40"));
        Out.WriteLine(deserialized.Dump());
    }

    [Fact]
    public void WorkflowInfoListsUsersAndGroups() {
        var definition = new WorkflowSpec() {
            StartAt = "Foo1",
            Steps = {
                ["Foo1"] = new InputStepSpec {
                    Next = "Foo2",
                    Inputs = {
                        ["Approval"] = new ApprovalInputSpec {
                            Users = { "foo@bar.com" }
                        }
                    }
                },
                ["Foo2"] = new InputStepSpec {
                    End = true
                }
            },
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