using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Server.Orchestration;

namespace test;

public class WorkflowTest
{
    ITestOutputHelper Output;

    public WorkflowTest(ITestOutputHelper output)
    {
        Output = output;
    }

    [Fact]
    public void WorkflowDeserializesFromJson()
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

        var def = ((Prompt<bool?>)workflow.States["Foo1"].Prompts["SomeBool"]).Default;
        Output.WriteLine(def.GetType().Name);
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
            OrgId = 0,
            Workflow = workflow,
            CurrentState = workflow.StartAt,
            
        };

        execution.Run();

        execution.CurrentState.Should().Be("Foo3");
    }
    
    [Fact]
    public void HoldsAtBreakpoint() {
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
        };

        var execution = new Execution()
        {
            OrgId = 0,
            Workflow = workflow,
            CurrentState = workflow.StartAt,
            BreakPoints = new() {
                new() {State = "Foo2"}
            }
        };

        execution.Run();
        execution.CurrentState.Should().Be("Foo2");
        execution.Run();
        execution.CurrentState.Should().Be("Foo2");

        // Remove breakpoint
        execution.RemoveBreakpoint(new("Foo2", ExecutionStateStatus.Pending));
        execution.Run();
        execution.CurrentState.Should().Be("Foo3");
    }
    
    [Fact]
    public void HoldsWhenPromptsAreNotSatisfied() {
        var workflow = new Workflow() {
            StartAt = "Foo1",
            States = new() {
                ["Foo1"] = new TaskState() {
                    Next = "Foo2",
                    Prompts = new() {
                        ["Stuff"] = new BooleanPrompt() {
                            
                        }
                    }
                },
                ["Foo2"] = new TaskState() {
                    Next = "Foo3"
                },
                ["Foo3"] = new TaskState() {
                    End = true
                }
            },
        };

        var execution = new Execution()
        {
            OrgId = 0,
            Workflow = workflow,
            CurrentState = workflow.StartAt,
            BreakPoints = new() {
                new() {State = "Foo2"}
            }
        };

        execution.Run();
        execution.CurrentState.Should().Be("Foo1");
    }
}