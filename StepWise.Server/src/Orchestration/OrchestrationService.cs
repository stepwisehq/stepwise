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

    public async Task<Run?> CreateExecution(
        int orgId,
        Guid workflowId,
        int? revision = null,
        CancellationToken cancellationToken = default) {
        var revisions = db.WorkflowRevisions
            .Where(workflow => workflow.OrgId == orgId && workflow.WorkflowId == workflowId);
        var workflow = revision is int exactRevision
            ? await revisions.SingleOrDefaultAsync(workflow => workflow.Revision == exactRevision, cancellationToken)
            : await revisions.OrderByDescending(workflow => workflow.Revision).FirstOrDefaultAsync(cancellationToken);

        if (workflow is null) return null;
        if (workflow.Definition.Steps.Count == 0)
            throw new InvalidOperationException("Workflows without steps cannot be executed.");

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

        await using var tx = await db.Database.UseExistingOrNewTransaction();
        db.Add(execution);
        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await ApplyReportAsync(orgId, report, jobs, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await (tx?.CommitAsync(cancellationToken) ?? Task.CompletedTask);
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

    public async Task<WorkflowRevision> CreateWorkflowRevision(
        int orgId,
        Guid workflowId,
        Guid authorId,
        WorkflowSpec definition,
        string? name = null,
        CancellationToken cancellationToken = default) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var workflowOwner = await db.Workflows
            .TagWith(UpdateTags.ForUpdate)
            .SingleOrDefaultAsync(workflow => workflow.OrgId == orgId && workflow.Id == workflowId, cancellationToken)
            ?? throw new InvalidOperationException("Workflow not found.");
        var latestRevision = await db.WorkflowRevisions
            .Where(revision => revision.OrgId == orgId && revision.WorkflowId == workflowId)
            .OrderByDescending(revision => revision.Revision)
            .FirstAsync(cancellationToken);

        // var definition = WorkflowDefinition.FromJson(dto.Definition);
        var validation = wfValidator.Validate(definition);
        if (!validation.IsValid) throw new ValidationException(validation.Errors);

        var workflow = new WorkflowRevision() {
            WorkflowId = workflowOwner.Id,
            OrgId = workflowOwner.OrgId,
            AuthorId = authorId,
            Name = name ?? latestRevision.Name,
            Definition = definition,
            Revision = latestRevision.Revision + 1
        };

        db.Add(workflow);
        await db.SaveChangesAsync(cancellationToken);
        await (tx?.CommitAsync(cancellationToken) ?? Task.CompletedTask);

        return workflow;
    }

    public async Task<bool> Respond(int orgId, Guid executionId, Response response) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null || execution.Status != RunStatus.Running) return false;

        execution.Respond(response);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await ApplyReportAsync(orgId, report, jobs);
        await db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    public async Task<bool> Review(int orgId, Guid executionId, Review review) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null || execution.Status != RunStatus.Running) return false;

        execution.Review(review);

        var env = new RunEnvironment();
        var report = await execution.Execute(env);
        await ApplyReportAsync(orgId, report, jobs);
        await db.SaveChangesAsync();

        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    public async Task<bool> Stop(int orgId, Guid executionId) {
        await using var tx = await db.Database.UseExistingOrNewTransaction();

        var execution = await _LoadForUpdate(executionId, orgId);
        if (execution is null || execution.Status != RunStatus.Running) return false;

        foreach (var task in execution.Steps.OfType<TaskStep>().Where(task => task.AttemptStatus == AttemptStatus.Active))
            task.AttemptStatus = AttemptStatus.Cancelled;
        execution.Stop();

        var taskIds = execution.Steps.Where(s => s is TaskStep).Select(s => s.Id).ToList();
        foreach (var id in taskIds) {
            await jobs.Delete(orgId, "task", id.ToString());
        }

        await db.SaveChangesAsync();
        await (tx?.CommitAsync() ?? Task.CompletedTask);
        return true;
    }

    internal static async Task ApplyReportAsync(int orgId, RunReport report, JobService jobs, CancellationToken cancellationToken = default) {
        foreach (var completed in report.CompletedTasks) {
            await jobs.Delete(orgId, "task", completed.Id.ToString(), cancellationToken);
        }

        foreach (var newTask in report.ScheduledTasks) {
            await jobs.Schedule(orgId, "task", newTask.Id.ToString(), cancellationToken);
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
