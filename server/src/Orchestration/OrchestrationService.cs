using Microsoft.EntityFrameworkCore;

using StepWise.Dto;
using StepWise.Data.Models;
using StepWise.Data.Extensions;
using StepWise.Orchestration;
using StepWise.Services.Storage;
using System.IO.Pipelines;
using StepWise.Data.Interceptors;
using FluentValidation;
using System.Text.Json.Nodes;
using StepWise.Json.Extensions;
using System.Security.Claims;
using StepWise.Server;

namespace StepWise.Services;

public class OrchestrationService(IUserAccessor user, StepWiseDbContext db, JobService jobs, FileSystem fs, IValidator<WorkflowSpec> wfValidator) {
    private ClaimsPrincipal User => user.User;

    public async Task<Run?> CreateExecution(int orgId, Guid workflowId) {
        var workflow = await db.WorkflowRevisions
            .Where(w => w.OrgId == orgId && w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .Take(1)
            .FirstOrDefaultAsync();

        if (workflow is null) return null;

        // Console.WriteLine(workflow.Dump());

        var wfInfo = workflow.Definition.Info();
        var users = await db.Users
            .Include(u => u.OrgMemberships)
            .Where(
                u => u.OrgMemberships.Any(m => m.OrgId == orgId)
                && ( wfInfo.Users.Contains(u.UserName!)) || u.Id == User.GetId())
            .ToListAsync();

        var execution = workflow.Create(new() {
            AuthorId = User.GetId(),
            UserMap = users.ToDictionary(u => u.UserName!, u => u.Id)
        });

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(orgId, report);

        db.Add(execution);
        await db.SaveChangesAsync();

        return execution;
    }

    public async Task<RunAttachment> CreateExecutionAttachment(Guid userId, Run execution, FileCreateDto dto, PipeReader reader, Guid? stepId = null) {
        await using var tx = await db.Database.BeginTransactionAsync();

        var prefixKey = stepId is null ? execution.Id : stepId;

        var name = $"{prefixKey}/{dto.Name}";

        var file = await fs.SaveAsync(new() {
            OrgId = execution.OrgId,
            ContainerName = "execution-attachments",
            Size = dto.ContentLength,
            MediaType = dto.MediaType,
            Name = name,
        }, reader);
        if (file is null) throw new Exception("Failed to save file.");

        var exAttachment = new RunAttachment() {
            OrgId = file.OrgId,
            AuthorId = userId,
            FileId = file.Id,
            RunId = execution.Id,
            StepId = stepId,
            File = file,
        };
        db.Add(exAttachment);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return exAttachment;
    }

    public async Task<WorkflowRevision> CreateWorkflowRevision(int orgId, Guid workflowId, Guid authorId, WorkflowSpec definition) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var dbWorkflow = await db.WorkflowRevisions
            .TagWith(UpdateTags.ForUpdate)
            .Where(w => w.OrgId == orgId && w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (dbWorkflow is null) throw new Exception("Workflow revision not found");

        // var definition = WorkflowDefinition.FromJson(dto.Definition);
        var validation = wfValidator.Validate(definition);

        var workflow = new WorkflowRevision() {
            WorkflowId = dbWorkflow.WorkflowId,
            OrgId = dbWorkflow.OrgId,
            AuthorId = authorId,
            Name = dbWorkflow.Name,
            Definition = definition,
            Revision = dbWorkflow.Revision + 1
        };

        db.Add(workflow);
        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return workflow;
    }

    public async Task<bool> Respond(int orgId, Guid executionId, Response response) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null) return false;

        execution.Respond(response);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(orgId, report);
        await db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    public async Task<bool> Review(int orgId, Guid executionId, Review review) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null) return false;

        execution.Review(review);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(orgId, report);
        await db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    public async Task TaskSucceed(Guid executionId, Guid token, ITaskResult result) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId);

        var task = execution.Steps.First(s => s is TaskStep && (s as TaskStep)!.Token == token) ?? throw new Exception("Unable to locate task!");
        execution.HandleTaskResult(task.Key, result);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(task.OrgId, report);

        await db.SaveChangesAsync();
        await jobs.Delete(task.Id.ToString());

        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }

    public async Task<bool> Stop(int orgId, Guid executionId) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null) return false;

        execution.Stop();

        var taskIds = execution.Steps.Where(s => s is TaskStep).Select(s => s.Id).ToList();
        foreach (var id in taskIds) {
            await jobs.Delete(id.ToString());
        }

        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    public async Task<List<TaskWorkload>> GetTasks(int limit = 1) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var checkedOutJobs = await jobs.Checkout(limit);

        var stepGuids = checkedOutJobs.Select(j => Guid.Parse(j.Key)).ToList();

        List<Guid> stepKeys = checkedOutJobs.Select(j => Guid.Parse(j.Key)).ToList();
        var s = await db.RunSteps
            .Where(s => stepKeys.Contains(s.Id))
            .Join(db.RunData, e => e.Id, d => d.InputStepId, (s, d) => new {Input = d, Step = s})
            .Join(db.Runs, e => e.Step.RunId, e => e.Id, (s, Execution) => new { s.Input, s.Step, Execution})
            .ToListAsync();

        List<TaskWorkload> workloads = [];

        foreach (var job in checkedOutJobs) {
            var taskInfo = s.First(s => s.Step.Id == Guid.Parse(job.Key));
            if (taskInfo is null) continue;
            if (taskInfo.Step is not TaskStep task) continue;
            task.Token = job.Reservation;
            workloads.Add(new() {
                Execution = taskInfo.Execution,
                TaskStep = task,
                Input = taskInfo.Input?.Data,
                Token = job.Reservation
            });
        }

        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return workloads;
    }

    private async Task _Schedule(int orgId, RunReport report) {
        foreach (var completed in report.CompletedTasks) {
            await jobs.Delete(completed.Id.ToString());
        }

        foreach (var newTask in report.ScheduledTasks) {
            await jobs.Schedule(orgId, "task", newTask.Id.ToString());
        }
    }

    private async Task<Run> _LoadForUpdate(Guid executionId) =>
        await _LoadForUpdate(executionId, null)
        ?? throw new InvalidOperationException($"Execution {executionId} not found.");

    private async Task<Run?> _LoadForUpdate(Guid executionId, int? orgId) {
        IQueryable<Run> Scope(IQueryable<Run> query) =>
            orgId is int selectedOrgId ? query.Where(e => e.OrgId == selectedOrgId) : query;

        var lockedExecutionId = await Scope(db.Runs)
            .Where(e => e.Id == executionId)
            .Select(e => (Guid?)e.Id)
            .TagWith(UpdateTags.ForUpdate)
            .FirstOrDefaultAsync();

        if (lockedExecutionId is null) return null;

        var execution = await Scope(db.Runs)
            .Include(e => e.Data)
            .Include(e => e.Workflow)
            .Include(e => e.Steps)
            .ThenInclude(e => e.Inputs)
            .SingleAsync(e => e.Id == lockedExecutionId);

        // await db.ExecutionResponses.Where(e => e.ExecutionId == executionId).LoadAsync();
        execution.Init();

        return execution;
    }
}

public record TaskWorkload {
    public JsonNode? Input { get; init; }
    public required Guid Token { get; init; }
    public required Run Execution { get; init; }
    public required TaskStep TaskStep { get; init; }
}
