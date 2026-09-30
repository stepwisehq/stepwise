using System.ComponentModel.DataAnnotations;
using System.Text.Json;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FluentValidation;

using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using StepWise.Orchestration.Dto;
using StepWise.Services.Storage;
using StepWise.Services;
using System.Data.Common;
using StepWise.Data.Interceptors;


namespace StepWise.Server.Controllers;

[ApiController]
public class OrchestrationController (
    StepWiseDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ILogger<OrgsController> logger,
    IValidator<WorkflowSpec> wfValidator,
    TaskRegistry taskRegistry,
    FileSystem fileSystem,
    HttpContextLinkGenerator linkGen,
    OrchestrationService orch,
    IOrgAccessor org) : ControllerBase
{

    private readonly ILogger<OrgsController> _logger = logger;
    private readonly HttpContextLinkGenerator _linkGen = linkGen;
    private readonly StepWiseDbContext _db = db;
    private readonly UserManager<ApplicationUser> _userM = userManager;
    private readonly FileSystem _fs = fileSystem;
    private readonly OrchestrationService _orch = orch;
    private readonly IOrgAccessor _org = org;
    private readonly IValidator<WorkflowSpec> _wfValidator = wfValidator;
    private readonly IAuthorizationService _auth = authorizationService;
    private readonly TaskRegistry _taskRegistry = taskRegistry;


    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/workflows/{workflowId:Guid}", Name = "WorkflowGet")]
    public async Task<ActionResult<WorkflowDto>> GetStateMachine(int orgId, Guid workflowId, [FromQuery]int? revision) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        WorkflowRevision? workflow;

        if (revision is null)
            workflow = await _db.WorkflowRevisions
                .Where(w => w.OrgId == orgId && w.WorkflowId == workflowId)
                .OrderByDescending(w => w.Revision)
                .FirstOrDefaultAsync();
        else
            workflow = await _db.WorkflowRevisions
                .Where(w => w.OrgId == orgId && w.WorkflowId == workflowId && w.Revision == revision)
                .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {workflowId} not found.");

        return workflow.ToDto();
    }

    [HttpPut("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/workflows/{workflowId:Guid}", Name = "WorkflowUpdate")]
    public async Task<ActionResult<WorkflowDto>> PutStateMachine(int orgId, Guid workflowId, [Required]WorkflowCreateDto dto) {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        var authorId = Guid.Parse(userId);

        await using var tx = _db.Database.BeginTransaction();

        var dbWorkflow = await _db.WorkflowRevisions
            .TagWith(UpdateTags.ForUpdate)
            .Where(w => w.OrgId == orgId && w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (dbWorkflow is null) return NotFound($"Workflow {workflowId} not found.");

        var definition = WorkflowSpec.FromJson(dto.Definition);
        var validation = _wfValidator.Validate(definition);

        var workflow = new WorkflowRevision() {
            WorkflowId = dbWorkflow.WorkflowId,
            OrgId = dbWorkflow.OrgId,
            AuthorId = authorId,
            Name = dto.Name,
            Definition = definition,
            Revision = dbWorkflow.Revision + 1
        };

        _db.Add(workflow);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return workflow.ToDto();
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/workflows", Name = "WorkflowCreate")]
    public async Task<ActionResult<bool>> CreateWorkflow(int orgId, [Required]WorkflowCreateDto dto) {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = Guid.Parse(_userM.GetUserId(User)!);

        var definition = WorkflowSpec.FromJson(dto.Definition);
        var validation = _wfValidator.Validate(definition);

        var workflow = new Workflow() {
            OrgId = orgId,
            Name = dto.Name,
            AuthorId = userId,
            Revisions = new() { new WorkflowRevision() {
                OrgId = orgId,
                AuthorId = userId,
                Name = dto.Name,
                Definition = definition
            }}
        };

        _db.Add(workflow);
        await _db.SaveChangesAsync();

        return true;
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/workflows/{id:Guid}/executions", Name = "ExecutionCreate")]
    public async Task<ActionResult<ExecutionDto>> CreateExecution(int orgId, Guid id) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var run = await _orch.CreateExecution(orgId, id);
        if (run is null) return NotFound();

        return run.ToDto();
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:Guid}/stop", Name = "ExecutionStop")]
    public async Task<ActionResult<bool>> StopExecution(int orgId, Guid executionId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        if (!await _orch.Stop(orgId, executionId)) return NotFound();

        return true;
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/executions/{id:guid}", Name = "ExecutionGet")]
    public async Task<ActionResult<ExecutionDto>> GetExecution(Guid id) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(_org.Id), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var execution = await _db.Runs
            .Include(e => e.Author)
            .Include(e => e.Workflow)
            .Include(e => e.Steps)
            .ThenInclude(e => e.Inputs)
            .Where(e => e.OrgId == _org.Id && e.Id == id)
            .FirstOrDefaultAsync();
        // await _db.ExecutionResponses.
        //     Where(e => e.ExecutionId == id)
        //     .Include(e => e.Author)
        //     .LoadAsync();

        if (execution is null) return NotFound($"Execution {id} not found.");

        await _db.RunData.Where(d => d.RunId == execution.Id).LoadAsync();

        var dto = execution.ToDto();
        return dto;
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/executions/user", Name="ExecutionGetForUser")]
    public async Task<ActionResult<List<ExecutionDto>>> GetExecutionsForUser() {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = User.GetId();
        var executions = await _db.Runs
            .Where(e => e.OrgId == orgId && e.AuthorId == userId)
            .Include(e => e.Author)
            .Include(e => e.Workflow)
            .Include(e => e.Steps)
            .ThenInclude(e => e.Inputs)
            .Include(e => e.Data)
            .ToListAsync();

        return executions.Select(e => e.ToDto()).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/steps/user", Name="StepActivityGetForUser")]
    public async Task<ActionResult<List<StepActivityDto>>> GetStepActivityForUser() {
        var orgId = _org.Id;
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = User.GetId();

        var activity = await _db.RunSteps
            .OfType<InputStep>()
            .Where(s =>
                s.OrgId == orgId &&
                s.ReviewUsers.Contains(userId) &&
                s.Status == StepStatus.Running)
            .Join(
                _db.RunbookRuns.Where(run => run.OrgId == orgId),
                step => step.RunId,
                run => run.RunId,
                (Step, Execution) => new {Step, Execution})
            .Join(
                _db.Runbooks.Where(runbook => runbook.OrgId == orgId),
                activity => activity.Execution.RunbookId,
                runbook => runbook.Id,
                (activity, Runbook) => new {activity.Step, activity.Execution, Runbook})
            .ToListAsync();

        var stepsWithRunbookEx = activity.Select(a => new {a.Step, a.Execution, a.Runbook}).DistinctBy(a => a.Step).ToList();

        return stepsWithRunbookEx.Select(a => a.Step.ToStepActivityDto(a.Execution.Id, a.Runbook.Name)).ToList();
    }

    // [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:guid}/responses", Name = "ExecutionResponseCreate")]
    // public async Task<ActionResult<bool>> PostResponse(int orgId, Guid executionId, [Required]ResponseCreateDto dto) {
    //     var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
    //     if (!authResult.Succeeded) return Forbid();

    //     var execution = await _db.Executions
    //         .Include(e => e.Workflow)
    //         .Include(e => e.Steps)
    //         .ThenInclude(e => e.Inputs)
    //         .Where(e => e.Id == executionId)
    //         .FirstAsync();
    //     await _db.ExecutionResponses.Where(e => e.ExecutionId == executionId).LoadAsync();
    //     execution.Init();


    //     execution.Respond(dto.Step, dto.Input, dto.GetValue());
    //     execution.Run();

    //     await _db.SaveChangesAsync();

    //     return true;
    // }

    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:guid}/responses-bulk", Name = "ExecutionResponseBulkCreate")]
    public async Task<ActionResult<bool>> PostBulkResponse(int orgId, Guid executionId, [Required]BulkResponseCreateDto dto) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var userId = User.GetId();
        if (!await _orch.Respond(orgId, executionId, dto.ToResponses(userId))) return NotFound();

        return true;
    }

    [HttpPost("/api/v{apiVersion:apiVersion}/executions/{executionId:guid}/review", Name = "ExecutionReviewCreate")]
    public async Task<ActionResult<bool>> PostReview(Guid executionId, [Required]ReviewCreateDto dto) {
        var orgId = _org.Id;
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var userId = User.GetId();
        var review = dto.ToReview(userId);

        if (!await _orch.Review(orgId, executionId, review)) return NotFound();

        return true;
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/tasks", Name = "TaskList")]
    public async Task<ActionResult<List<TaskDto>>> ListTasks(int orgId) {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();

        var tasks = await _taskRegistry.ListTasksAsync();
        return tasks.Select(t => new TaskDto() {
            Name = t.Name,
            PropSchema = JsonSerializer.Serialize(t.PropSchema)
        }).ToList();
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:Guid}/attachments", Name="ExecutionAttachmentCreate")]
    public async Task<ActionResult<ExecutionAttachmentDto>> CreateAttachment(
        [FromRoute][Required]int orgId,
        [FromRoute][Required]Guid executionId,
        [FromHeader]FileCreateDto dto)
    {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();
        return await _CreateStepAttachment(orgId, dto, executionId, null);
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:Guid}/steps/{stepId:Guid}/attachments", Name="ExecutionStepAttachmentCreate")]
    public async Task<ActionResult<ExecutionAttachmentDto>> CreateStepAttachment(
        [FromRoute][Required]int orgId,
        [FromRoute][Required]Guid executionId,
        [FromRoute][Required]Guid stepId,
        [FromHeader]FileCreateDto dto)
    {
        var authResult = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authResult.Succeeded) return Forbid();
        return await _CreateStepAttachment(orgId, dto, executionId, stepId);
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:Guid}/attachments", Name="ExecutionAttachmentList")]
    public async Task<ActionResult<List<ExecutionAttachmentDto>>> ListAttachments(
        [FromRoute][Required]int orgId,
        [FromRoute][Required]Guid executionId)
    {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        if (await FindExecutionResource(orgId, executionId) is null) return NotFound();

        var attachments = await _db.RunAttachments
            .Where(a => a.OrgId == orgId && a.RunId == executionId)
            .Include(a => a.File).ToListAsync();

        return attachments.Select(a => {
            var downloadUrl = _linkGen.GetUriByAction(
                controller: "Files",
                action: nameof(FilesController.GetFile),
                values: new {orgId = a.OrgId, fileId = a.FileId}
            )!.ToString();

            return ExecutionAttachmentDto.FromEntity(a, downloadUrl);
        }).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/executions/{executionId:Guid}/steps/{stepId:Guid}/attachments", Name="ExecutionStepAttachmentList")]
    public async Task<ActionResult<List<ExecutionAttachmentDto>>> ListStepAttachments(
        [FromRoute][Required]int orgId,
        [FromRoute][Required]Guid executionId,
        [FromRoute][Required]Guid stepId)
    {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        if (await FindExecutionResource(orgId, executionId, stepId) is null) return NotFound();

        var attachments = await _db.RunAttachments
            .Where(a => a.OrgId == orgId && a.RunId == executionId && a.StepId == stepId)
            .Include(a => a.File).ToListAsync();

        return attachments.Select(a => {
            var downloadUrl = _linkGen.GetUriByAction(
                controller: "Files",
                action: nameof(FilesController.GetFile),
                values: new {orgId = a.OrgId, fileId = a.FileId}
            )!.ToString();

            return ExecutionAttachmentDto.FromEntity(a, downloadUrl);
        }).ToList();
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{orgId:int}/workflows/{workflowId:Guid}/timings", Name="WorkflowHistoryGet")]
    public async Task<ActionResult<List<ExecutionReportDto>>> GetWorkflowHistory(int orgId, Guid workflowId) {
        var authRes = await _auth.AuthorizeAsync(User, new OrgKey(orgId), OrgOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var executions = await _db.Runs
            .Where(e => e.OrgId == orgId && e.Workflow.WorkflowId == workflowId && e.FinishedAt != null)
            .Include(e => e.Steps)
            .OrderByDescending(e => e.StartedAt)
            .Take(10)
            .ToListAsync();

        var reports = executions.Select(e => e.ToReport()).ToList();

        return reports;
    }

    private async Task<ActionResult<ExecutionAttachmentDto>> _CreateStepAttachment(int orgId, FileCreateDto dto, Guid executionId, Guid? stepId = null) {
        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        var execution = await FindExecutionResource(orgId, executionId, stepId);
        if (execution is null) return NotFound();

        try {
            var exAttachment = await _orch.CreateExecutionAttachment(Guid.Parse(userId), execution, dto, Request.BodyReader, stepId);
            var file = exAttachment.File;

            var link = _linkGen.GetUriByAction(
                controller: "Files",
                action: nameof(FilesController.GetFile),
                values: new {orgId = execution.OrgId, fileId = file.Id}
            );

            if (link == null) return BadRequest();

            return ExecutionAttachmentDto.FromEntity(exAttachment, link.ToString()!);
        } catch (DbUpdateException ex) {
            if (ex.InnerException is DbException dbEx) {
                if (dbEx.SqlState == "23505") return BadRequest($"File {dto.Name} already exists.");
            }
            throw;
        }
    }

    private async Task<Run?> FindExecutionResource(int orgId, Guid executionId, Guid? stepId = null) {
        var executions = _db.Runs.Where(execution =>
            execution.OrgId == orgId && execution.Id == executionId);

        if (stepId is Guid selectedStepId) {
            executions = executions.Where(execution => execution.Steps.Any(step =>
                step.OrgId == execution.OrgId && step.Id == selectedStepId));
        }

        return await executions.SingleOrDefaultAsync();
    }
}

public record TaskDto {
    [Required]public required string Name { get; init; }
    public string? PropSchema { get; init; }
}
