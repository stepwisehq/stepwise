using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Orchestration;

namespace test;

public class UnitTest1
{
    ITestOutputHelper Output;

    public UnitTest1(ITestOutputHelper output)
    {
        Output = output;
    }

    [Fact]
    public void Test1()
    {

        JsonSerializerOptions options = new JsonSerializerOptions{
            Converters ={
                new JsonStringEnumConverter()
            },

        };

        var workflow = JsonSerializer.Deserialize<Workflow>("""
        {
            "StartAt": "Foo1",
            "States": {
                "Foo1": {
                    "Type": "Task",
                    "Next": "Foo12",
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
        """, options);

        Output.WriteLine(workflow.Dump());
    }

    [Fact]
    public void Test2() {
        var workflow = new Workflow() {
            StartAt = "Foo1",
            States = new() {
                ["Foo1"] = new TaskState() {
                    Next = "Foo2"
                },
                ["Foo2"] = new TaskState() {
                    Next = "Foo3"
                },
                ["Foo3"] = new TaskState() {
                    End = true
                }
            },
            BreakPoints = { new() {State = "Foo2"} }
        };

        var execution = new Execution()
        {
            Workflow = workflow,
            CurrentState = workflow.StartAt,
            
        };

        execution.Run();

        execution.CurrentState.Should().Be("Foo3");
    }
}