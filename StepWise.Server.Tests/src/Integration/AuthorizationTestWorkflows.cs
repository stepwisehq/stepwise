using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Orchestration;

namespace StepWise.Server.Tests;

public static class AuthorizationTestWorkflows
{
    public static async Task<Workflow> CreateAsync(
        CustomWebApplicationFactory<Program> factory,
        int organizationId,
        Guid authorId,
        string name,
        WorkflowSpec? definition = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var workflow = new Workflow {
            OrgId = organizationId,
            AuthorId = authorId,
            Name = name,
            Revisions = [new WorkflowRevision {
                OrgId = organizationId,
                AuthorId = authorId,
                Name = name,
                Definition = definition ?? CompletedSpec(),
            }],
        };
        db.Workflows.Add(workflow);
        await db.SaveChangesAsync();
        return workflow;
    }

    public static WorkflowSpec CompletedSpec() => new() {
        StartAt = "Complete",
        Steps = {
            ["Complete"] = new PassStepSpec {End = true},
        },
    };

    public static WorkflowSpec TaskSpec() => new() {
        StartAt = "Task",
        Steps = {
            ["Task"] = new TaskStepSpec {
                Task = "TestTask",
                End = true,
            },
        },
    };

    public static WorkflowSpec ResponseSpec() => new() {
        StartAt = "Input",
        Steps = {
            ["Input"] = new InputStepSpec {End = true},
        },
    };

    public static WorkflowSpec ReviewSpec(string reviewerEmail) => new() {
        StartAt = "Input",
        Steps = {
            ["Input"] = new InputStepSpec {
                End = true,
                Review = new() {Users = [reviewerEmail]},
            },
        },
    };
}
