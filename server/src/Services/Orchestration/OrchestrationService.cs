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
using StepWise.KeyValueStorage;

namespace StepWise.Services;

public class OrchestrationService(
    IUserAccessor user,
    StepWiseDbContext db,
    JobService jobs,
    FileSystem fs,
    IValidator<WorkflowSpec> wfValidator,
    KeyValueService kv)
{
    private ClaimsPrincipal User => user.User;
    private readonly StepWiseDbContext _db = db;
    private readonly FileSystem _fs = fs;
    private readonly JobService _jobs = jobs;
    private readonly IValidator<WorkflowSpec> _wfValidator = wfValidator;
    private readonly KeyValueService _kv = kv;

    public async Task<Run> CreateExecution(int orgId, Guid workflowId) {
        var workflow = await _db.WorkflowRevisions
            .Where(w => w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .Take(1)
            .FirstOrDefaultAsync();

        if (workflow is null) throw new Exception($"Workflow {workflowId} not found.");

        // Console.WriteLine(workflow.Dump());

        var wfInfo = workflow.Definition.Info();
        var users = await _db.Users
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

        _db.Add(execution);
        await _db.SaveChangesAsync();

        return execution;
    }

    public async Task<RunAttachment> CreateExecutionAttachment(Guid userId, int orgId, FileCreateDto dto, PipeReader reader, Guid executionId, Guid? stepId = null) {
        await using var tx = await _db.Database.BeginTransactionAsync();


        var prefixKey = stepId is null ? executionId : stepId;

        var name = $"{prefixKey}/{dto.Name}";

        var file = await _fs.SaveAsync(new() {
            OrgId = orgId,
            ContainerName = "execution-attachments",
            Size = dto.ContentLength,
            MediaType = dto.MediaType,
            Name = name,
        }, reader);
        if (file is null) throw new Exception("Failed to save file.");

        var exAttachment = new RunAttachment() {
            Id = Guid.NewGuid(),
            OrgId = file.OrgId,
            AuthorId = userId,
            FileId = file.Id,
            RunId = executionId,
            StepId = stepId,
            File = file,
        };
        _db.Add(exAttachment);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return exAttachment;
    }

    public async Task<WorkflowRevision> CreateWorkflowRevision(int orgId, Guid workflowId, Guid authorId, WorkflowSpec definition) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var dbWorkflow = await _db.WorkflowRevisions
            .TagWith(UpdateTags.ForUpdate)
            .Where(w => w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (dbWorkflow is null) throw new Exception("Workflow revision not found");

        // var definition = WorkflowDefinition.FromJson(dto.Definition);
        var validation = _wfValidator.Validate(definition);

        var workflow = new WorkflowRevision() {
            WorkflowId = dbWorkflow.WorkflowId,
            OrgId = orgId,
            AuthorId = authorId,
            Name = dbWorkflow.Name,
            Definition = definition,
            Revision = dbWorkflow.Revision + 1
        };

        _db.Add(workflow);
        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return workflow;
    }

    public async Task Respond(int orgId, Guid executionId, Response response) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId);
        execution.Respond(response);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(orgId, report);
        await _db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }

    public async Task Review(int orgId, Guid executionId, Review review) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId);
        execution.Review(review);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(orgId, report);
        await _db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }

    public async Task TaskSucceed(Guid executionId, Guid token, ITaskResult result) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId);

        var task = execution.Steps.First(s => s is TaskStep && (s as TaskStep)!.Token == token) ?? throw new Exception("Unable to locate task!");
        execution.HandleTaskResult(task.Name, result);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await _Schedule(task.OrgId, report);

        await _db.SaveChangesAsync();
        await _jobs.Delete(task.Id.ToString());

        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }

    public async Task Stop(Guid executionId) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId);
        execution.Stop();

        var taskIds = execution.Steps.Where(s => s is TaskStep).Select(s => s.Id).ToList();
        foreach (var id in taskIds) {
            await _jobs.Delete(id.ToString());
        }

        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
    }

    public async Task<List<TaskWorkload>> GetTasks(int limit = 1) {
        await using var tx = await _db.Database.UseExistingOrNewTransaction();

        var jobs = await _jobs.Checkout(limit);

        var stepGuids = jobs.Select(j => Guid.Parse(j.Key)).ToList();

        List<Guid> stepKeys = jobs.Select(j => Guid.Parse(j.Key)).ToList();
        var s = await _db.RunSteps
            .Where(s => stepKeys.Contains(s.Id))
            .Join(_db.RunData, e => e.Id, d => d.InputStepId, (s, d) => new {Input = d, Step = s})
            .Join(_db.Runs, e => e.Step.RunId, e => e.Id, (s, Execution) => new { s.Input, s.Step, Execution})
            .ToListAsync();

        List<TaskWorkload> workloads = [];

        foreach (var job in jobs) {
            var taskInfo = s.First(s => s.Step.Id == Guid.Parse(job.Key));
            if (taskInfo is null) continue;
            if (taskInfo.Step is not TaskStep task) continue;
            var info = TemplateParser.Parse(((TaskStepSpec)task.Spec).Parameters);

            var variables = new List<KeyValue>();
            foreach (var varKey in info.Variables) {
                var variable = await _kv.Get(taskInfo.Execution.OrgId, null, varKey, KeyValueType.Variable);
                variables.Add(variable);
            }

            foreach (var secretKey in info.Secrets) {
                var secret = await _kv.Get(taskInfo.Execution.OrgId, null, secretKey, KeyValueType.Secret);
                variables.Add(secret);
            }

            var ctx = taskInfo.Execution.GetContextSet();

            task.Token = job.Reservation;
            workloads.Add(new() {
                Execution = taskInfo.Execution,
                TaskStep = task,
                Input = taskInfo.Input?.Data,
                Token = job.Reservation,
                Context = ctx,
                KeyValues = variables
            });
        }

        await _db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);

        return workloads;
    }

    private async Task _Schedule(int orgId, RunReport report) {
        foreach (var completed in report.CompletedTasks) {
            await _jobs.Delete(completed.Id.ToString());
        }

        foreach (var newTask in report.ScheduledTasks) {
            await _jobs.Schedule(orgId, "task", newTask.Id.ToString());
        }
    }

    private async Task<Run> _LoadForUpdate(Guid executionId) {
        await _db.Runs
            .Where(e => e.Id == executionId)
            .Select(e => e.Id)
            .TagWith(UpdateTags.ForUpdate)
            .FirstAsync();

        var execution = await _db.Runs
            .Include(e => e.Data)
            .Include(e => e.Workflow)
            .Include(e => e.Steps)
            .ThenInclude(e => e.Inputs)
            .Where(e => e.Id == executionId)
            .FirstAsync();

        // await _db.ExecutionResponses.Where(e => e.ExecutionId == executionId).LoadAsync();
        execution.Init();

        return execution;
    }
}

public record TaskWorkload {
    public JsonNode? Input { get; init; }
    public required Guid Token { get; init; }
    public required Run Execution { get; init; }
    public required TaskStep TaskStep { get; init; }
    public required StepContextSet Context { get; init; }
    public required List<KeyValue> KeyValues { get; init; }
}