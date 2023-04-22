using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;
using FluentAssertions;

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
    public void WorkflowValidation() {
        var workflow = WorkflowDefinition.FromJson(Json);
        Out.WriteLine(workflow.Dump());

        var validator = new Validators();
        var res = validator.Validate(workflow);
        Out.WriteLine(res.Dump());
    }
}