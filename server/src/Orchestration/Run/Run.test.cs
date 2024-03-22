using Xunit;
using Xunit.Abstractions;
using FluentAssertions;


namespace StepWise.Orchestration.Test;

public class ExecutionTest
{
    public ITestOutputHelper Out;

    public ExecutionTest(ITestOutputHelper @out) { Out = @out; }

    private static RunEnvironment GetEnv() => new RunEnvironment { SecretResolver = new SimpleSecretResolver(new() {["Foo"] = "SuperSecret"}) };

    [Fact]
    public async void BasicExecutionTest() {
        Console.WriteLine("Foo");
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = [
                    new PassStepSpec {
                        Name = "Foo1",
                        Next = "Foo2"
                    },
                    new PassStepSpec {
                        Name = "Foo2",
                        Next = "Foo3"
                    },
                    new PassStepSpec {
                        Name = "Foo3",
                        End = true
                    }
                ],
            }
        };

        var execution = workflow.Create();
        await execution.Execute(GetEnv());

        execution.CurrentStep!.Name.Should().Be("Foo3");
        execution.Steps.ForEach(s => s.Status.Should().Be(StepStatus.Succeeded));
        execution.Status.Should().Be(RunStatus.Succeeded);
    }

    [Fact]
    public async void HoldsWhenInputNotSubmitted() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = [
                    new InputStepSpec() {
                        Name = "Foo1",
                        Next = "Foo2",
                    },
                    new PassStepSpec() {
                        Name = "Foo2",
                        End = true
                    }
                ],
            }
        };

        var execution = workflow.Create();

        await execution.Execute(GetEnv());
        execution.CurrentStep!.Name.Should().Be("Foo1");
        var state = execution.StepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        await execution.Respond(new(Guid.Empty, "Foo1", [])).Execute(GetEnv());
        execution.CurrentStep!.Name.Should().Be("Foo2");
    }

    [Fact]
    public async void HoldsWhenReviewNotSatisfied() {
        var userId = Guid.NewGuid();

        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = [
                    new InputStepSpec() {
                        Name = "Foo1",
                        Next = "Foo2",
                        Review = new() {
                            Users = ["foo@bar.com"]
                        },
                    },
                    new PassStepSpec() {
                        Name = "Foo2",
                        End = true
                    }
                ],
            }
        };

        var execution = workflow.Create(new() {
            UserMap = { ["foo@bar.com"] = userId }
        });

        await execution.Execute(GetEnv());
        execution.CurrentStep!.Name.Should().Be("Foo1");
        var state = execution.StepsByKey["Foo1"];
        state.Status.Should().Be(StepStatus.Running);
        await execution.Review(new() {AuthorId = userId, StepKey = "Foo1", Decision = true}).Execute(GetEnv());
        execution.CurrentStep!.Name.Should().Be("Foo2");
    }

    [Fact]
    public async void PassesData() {
        var userId = Guid.NewGuid();

        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Foo1",
                Steps = [
                    new PassStepSpec {
                        Name = "Foo1",
                        Next = "Foo2",
                        Parameters = new() {
                            ["Foo"] = "bar"
                        }
                    },
                    new PassStepSpec() {
                        Name = "Foo2",
                        Result = "buzz",
                        ReturnPath = "$.fizz",
                        End = true
                    }
                ],
            }
        };

        var execution = workflow.Create();

        await execution.Execute(GetEnv());
        execution.CurrentStep!.Name.Should().Be("Foo2");
    }

    [Fact]
    public async void TaskFailureFailsExecution() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Task",
                Steps = [
                    new TaskStepSpec {
                        Name = "Task",
                        Task = "TestTask",
                        Next = "End",
                    },
                    new PassStepSpec() {
                        Name = "Task",
                        End = true
                    }
                ],
            }
        };

        var execution = workflow.Create();
        await execution.Execute(GetEnv());

        execution.CurrentStep!.Name.Should().Be("Task");
        execution.HandleTaskResult("Task", new TaskResult {
            Success = false,
            Error = "Test.Fail",
            Cause = "Test has failed"
        });
        await execution.Execute(GetEnv());

        execution.Status.Should().Be(RunStatus.Failed);
    }

    [Fact]
    public async void RendersSecrets() {
        var workflow = new WorkflowRevision() {
            OrgId = 0,
            AuthorId = Guid.NewGuid(),
            Definition = new() {
                StartAt = "Pass",
                Steps = [
                    new PassStepSpec() {
                        Name = "Pass",
                        End = true,
                        Parameters = new() {
                            ["Foo"] = "{{ secrets.Foo }}"
                        }
                    }
                ]
            }
        };

        var execution = workflow.Create();
        await execution.Execute(GetEnv());
        Assert.True((string)execution.Data.Last().Data["Foo"] == "SuperSecret");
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