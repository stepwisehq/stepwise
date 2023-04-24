using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;
using FluentAssertions;
using StepWise.Dto;
using StepWise.Server.Orchestration;

namespace test;

public class ExecutionTest
{
    public ITestOutputHelper Out;

    public ExecutionTest(ITestOutputHelper @out) { Out = @out; }

    [Fact]
    public void BasicExecutionTest() {
        var workflow = new Workflow() {
            OrgId = 0,
            Definition = new() {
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
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow
        );

        Out.WriteLine(execution.Dump());

        execution.Run();

        execution.CurrentState.Should().Be("Foo3");
        execution.ExecutionStates.ForEach(s => s.Status.Should().Be(ExecutionStateStatus.Succeeded));
        execution.Status.Should().Be(ExecutionStatus.Succeeded);
    }

    [Fact]
    public void HoldsAtBreakpoint() {
        var workflow = new Workflow {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = {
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
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow,
            breakpoints: new() {
                new() {State = "Foo2"}
            }
        );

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
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = new() {
                    ["Foo1"] = new TaskState() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPrompt() { },
                            ["Stuff2"] = new TextPrompt() { }
                        }
                    },
                    ["Foo2"] = new TaskState() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new TaskState() {
                        End = true
                    }
                },
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow
        );

        execution.Run();
        execution.CurrentState.Should().Be("Foo1");
        var state = execution.ExecutionStatesByName["Foo1"];
        state.Status.Should().Be(ExecutionStateStatus.Running);
        execution.Respond("Foo1", "Stuff", true);
        execution.Run();
        execution.CurrentState.Should().Be("Foo1");
        execution.Respond("Foo1", "Stuff2", "Hello World!");
        execution.Run();
        execution.CurrentState.Should().Be("Foo3");
    }
    
    [Fact]
    public void BasicExecutionDtoTest() {
        var workflow = new Workflow() {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = new() {
                    ["Foo1"] = new TaskState() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPrompt() { },
                            ["Stuff2"] = new TextPrompt() { }
                        }
                    },
                    ["Foo2"] = new TaskState() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new TaskState() {
                        End = true
                    }
                },
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow
        );
        
        execution.Respond("Foo1", "Stuff", true);

        var dto = ExecutionDto.FromEntity(execution);
        
        Out.WriteLine(dto.Dump());
    }
}