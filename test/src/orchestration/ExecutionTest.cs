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
                    ["Foo1"] = new PromptStep() {
                        Next = "Foo2"
                    },
                    ["Foo2"] = new PromptStep() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStep() {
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

        execution.CurrentStep!.Name.Should().Be("Foo3");
        execution.ExecutionSteps.ForEach(s => s.Status.Should().Be(ExecutionStepStatus.Succeeded));
        execution.Status.Should().Be(ExecutionStatus.Succeeded);
    }

    [Fact]
    public void HoldsAtBreakpoint() {
        var workflow = new Workflow {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = {
                    ["Foo1"] = new PromptStep() {
                        Next = "Foo2"
                    },
                    ["Foo2"] = new PromptStep() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStep() {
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
        execution.CurrentStep!.Name.Should().Be("Foo2");
        execution.Run();
        execution.CurrentStep!.Name.Should().Be("Foo2");

        // Remove breakpoint
        execution.RemoveBreakpoint(new("Foo2", ExecutionStepStatus.Pending));
        execution.Run();
        execution.CurrentStep!.Name.Should().Be("Foo3");
    }

    [Fact]
    public void HoldsWhenPromptsAreNotSatisfied() {
        var workflow = new Workflow() {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = new() {
                    ["Foo1"] = new PromptStep() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPrompt() { },
                            ["Stuff2"] = new TextPrompt() { }
                        }
                    },
                    ["Foo2"] = new PromptStep() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStep() {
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
        execution.CurrentStep!.Name.Should().Be("Foo1");
        var state = execution.ExecutionStepsByName["Foo1"];
        state.Status.Should().Be(ExecutionStepStatus.Running);
        execution.Respond("Foo1", "Stuff", true).Run();
        execution.CurrentStep!.Name.Should().Be("Foo1");
        execution.Respond("Foo1", "Stuff2", "Hello World!").Run();
        execution.CurrentStep!.Name.Should().Be("Foo3");
    }

    [Fact]
    public void BasicExecutionDtoTest() {
        var workflow = new Workflow() {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = new() {
                    ["Foo1"] = new TaskStep() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPrompt() { },
                            ["Stuff2"] = new TextPrompt() { }
                        }
                    },
                    ["Foo2"] = new TaskStep() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new TaskStep() {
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
    }

    [Fact]
    public void HoldsOnIncompleteTaskStep() {
        var workflow = new Workflow() {
            OrgId = 0,
            Definition = new() {
                StartAt = "Foo1",
                States = new() {
                    ["Foo1"] = new TaskStep() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPrompt() { },
                        }
                    },
                    ["Foo2"] = new TaskStep() {
                        End = true
                    }
                },
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow
        );

        execution.Respond("Foo1", "Stuff", true).Run();
        execution.CurrentStep!.Name.Should().Be("Foo1");
        execution.CompleteTask("Foo1").Run();
        execution.CurrentStep!.Name.Should().Be("Foo2");
    }
}