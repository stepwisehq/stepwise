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
                    ["Foo1"] = new InputStepSpec() {
                        Next = "Foo2"
                    },
                    ["Foo2"] = new InputStepSpec() {
                        Next = "Foo3"
                    },
                    ["Foo3"] = new InputStepSpec() {
                        End = true
                    }
                },
            }
        };

        var execution = workflow.Create();
        execution.Run();

        execution.CurrentStep!.Key.Should().Be("Foo3");
        execution.Steps.ForEach(s => s.Status.Should().Be(StepStatus.Succeeded));
        execution.Status.Should().Be(ExecutionStatus.Succeeded);
    }

    [Fact]
    public void HoldsWhenAckInputsAreNotSatisfied() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new InputStepSpec() {
                        Next = "Foo2",
                        Inputs = new() {
                            ["Stuff"] = new AckInputSpec() {}
                        }
                    },
                    ["Foo2"] = new PassStepSpec() {
                        End = true
                    }
                },
            }
        };

        var execution = workflow.Create();

        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo1");
        var state = execution.StepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        execution.Respond(new AckResponse(Guid.Empty, "Foo1", "Stuff")).Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
    }

    [Fact]
    public void HoldsWhenApprovalInputsAreNotSatisfied() {
        var userId = Guid.NewGuid();

        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new InputStepSpec() {
                        Next = "Foo2",
                        Inputs = new() {
                            ["Stuff"] = new ApprovalInputSpec() {
                                Users = { "foo@bar.com" }
                            }
                        }
                    },
                    ["Foo2"] = new PassStepSpec() {
                        End = true
                    }
                },
            }
        };

        var execution = workflow.Create(new() {
            UserMap = { ["foo@bar.com"] = userId }
        });

        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo1");
        var state = execution.StepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        execution.Respond(new ApprovalResponse(userId, "Foo1", "Stuff", true)).Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
    }

    [Fact]
    public void PassesData() {
        var userId = Guid.NewGuid();

        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = new() {
                    ["Foo1"] = new PassStepSpec() {
                        Next = "Foo2",
                        Parameters = new() {
                            ["Foo"] = "bar"
                        }
                    },
                    ["Foo2"] = new PassStepSpec() {
                        Result = "buzz",
                        ReturnPath = "$.fizz",
                        End = true
                    }
                },
            }
        };

        var execution = workflow.Create();

        execution.Run();
        execution.CurrentStep!.Key.Should().Be("Foo2");
    }

    [Fact]
    public void TaskFailureFailsExecution() {
        Console.WriteLine("Foo");
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Task",
                Steps = new() {
                    ["Task"] = new TaskStepSpec() {
                        Task = "TestTask",
                        Next = "End",
                    },
                    ["End"] = new PassStepSpec() {
                        End = true
                    }
                },
            }
        };

        var execution = workflow.Create();
        execution.Run();

        execution.CurrentStep!.Key.Should().Be("Task");
        execution.HandleTaskResult("Task", new TaskResult {
            Success = false,
            Error = "Test.Fail",
            Cause = "Test has failed"
        });
        execution.Run();

        execution.Status.Should().Be(ExecutionStatus.Failed);
    }

    // [Fact]
    // public void BasicExecutionDtoTest() {
    //     var workflow = new WorkflowRevision() {
    //         OrgId = 0,
    //         AuthorId = Guid.NewGuid(),
    //         Definition = new() {
    //             StartAt = "Foo1",
    //             Steps = new() {
    //                 ["Foo1"] = new PromptStepSpec() {
    //                     Next = "Foo2",
    //                     Prompts = new() {
    //                         ["Stuff"] = new BooleanPromptSpec() { },
    //                         ["Stuff2"] = new TextPromptSpec() { }
    //                     }
    //                 },
    //                 ["Foo2"] = new TaskStepSpec() {
    //                     Next = "Foo3"
    //                 },
    //                 ["Foo3"] = new TaskStepSpec() {
    //                     End = true
    //                 }
    //             },
    //         }
    //     };

    //     var execution = new Execution(
    //         orgId: 0,
    //         workflow: workflow
    //     );

    //     execution.Respond("Foo1", "Stuff", true);
    // }

    // [Fact]
    // public void HoldsOnIncompleteTaskStep() {
    //     var workflow = new WorkflowRevision() {
    //         OrgId = 0,
    //         AuthorId = Guid.NewGuid(),
    //         Definition = new() {
    //             StartAt = "Foo1",
    //             Steps = new() {
    //                 ["Foo1"] = new PromptStepSpec() {
    //                     Next = "Foo2",
    //                     Prompts = new() {
    //                         ["Stuff"] = new BooleanPromptSpec() { },
    //                     }
    //                 },
    //                 ["Foo2"] = new TaskStepSpec() {
    //                     End = true
    //                 }
    //             },
    //         }
    //     };

    //     var execution = new Execution(
    //         orgId: 0,
    //         workflow: workflow
    //     );

    //     execution.Respond("Foo1", "Stuff", true).Run();
    //     execution.CurrentStep!.Key.Should().Be("Foo2");
    //     execution.CompleteTask("Foo2").Run();
    //     execution.CurrentStep!.Key.Should().Be("Foo2");
    //     execution.Status.Should().Be(ExecutionStatus.Succeeded);
    // }
}