using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

using StepWise.Dto;


namespace StepWise.Orchestration.Test;

public class ExecutionTest
{
    public ITestOutputHelper Out;

    public ExecutionTest(ITestOutputHelper @out) { Out = @out; }

    [Fact]
    public void BasicExecutionTest() {
        Console.WriteLine("Foo");
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2"
                    },
                    ["Foo2"] = new PromptStepSpec() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStepSpec() {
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

        execution.CurrentStep!.Key.Should().Be("Foo3");
        execution.ExecutionSteps.ForEach(s => s.Status.Should().Be(StepStatus.Succeeded));
        execution.Status.Should().Be(ExecutionStatus.Succeeded);
    }

    [Fact]
    public void HoldsAtBreakpoint() {
        var workflow = new WorkflowRevision {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2"
                    },
                    ["Foo2"] = new PromptStepSpec() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStepSpec() {
                        End = true
                    }
                },
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow,
            breakpoints: new() {
                new() {Step = "Foo2"}
            }
        );

        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");

        // Remove breakpoint
        execution.RemoveBreakpoint(new("Foo2", StepStatus.Pending));
        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo3");
    }

    [Fact]
    public void HoldsWhenAckPromptsAreNotSatisfied() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new AckPromptSpec() {}
                        }
                    },
                    ["Foo2"] = new PromptStepSpec() {
                        End = true,
                        Prompts = new() {
                            ["Stuff"] = new AckPromptSpec() {}
                        }
                    },
                },
            }
        };

        var execution = new Execution(
            orgId: 0,
            workflow: workflow
        );

        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo1");
        var state = execution.ExecutionStepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        execution.Respond("Foo1", "Stuff", new AckResponse()).Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
    }

    [Fact]
    public void HoldsWhenPromptsAreNotSatisfied() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPromptSpec() { },
                            ["Stuff2"] = new TextPromptSpec() { }
                        }
                    },
                    ["Foo2"] = new PromptStepSpec() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new PromptStepSpec() {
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
        execution.CurrentStep!.Key.Should().Be("Foo1");
        var state = execution.ExecutionStepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        execution.Respond("Foo1", "Stuff", true).Run();
        execution.CurrentStep!.Key.Should().Be("Foo1");
        execution.Respond("Foo1", "Stuff2", "Hello World!").Run();
        execution.CurrentStep!.Key.Should().Be("Foo3");
    }

    [Fact]
    public void BasicExecutionDtoTest() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPromptSpec() { },
                            ["Stuff2"] = new TextPromptSpec() { }
                        }
                    },
                    ["Foo2"] = new TaskStepSpec() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new TaskStepSpec() {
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
    }

    [Fact]
    public void HoldsOnIncompleteTaskStep() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PromptStepSpec() {
                        Next = "Foo2",
                        Prompts = new() {
                            ["Stuff"] = new BooleanPromptSpec() { },
                        }
                    },
                    ["Foo2"] = new TaskStepSpec() {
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
        execution.CurrentStep!.Key.Should().Be("Foo2");
        execution.CompleteTask("Foo2").Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
        execution.Status.Should().Be(ExecutionStatus.Succeeded);
    }
}