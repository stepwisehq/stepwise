using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Security.Cryptography;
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
using StepWise.IO;
using StepWise.Orchestration;
using StepWise.Orchestration.Tasks;
using Json.Schema;
using StepWise.Services.Storage;
using StepWise.Services;

namespace StepWise.Controllers;

[ApiController]
public class OrchestrationController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly FileSystem _fs;
    private readonly OrchestrationService _orch;
    private readonly IValidator<WorkflowDefinition> _wfValidator;
    private readonly IAuthorizationService _auth;
    private readonly TaskRegistry _taskRegistry;

    public OrchestrationController (
    StepWiseDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ILogger<OrgsController> logger,
    IValidator<WorkflowDefinition> wfValidator,
    TaskRegistry taskRegistry,
    FileSystem fileSystem,
    HttpContextLinkGenerator linkGen,
    OrchestrationService orch) {
        _db = db;
        _fs = fileSystem;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _linkGen = linkGen;
        _wfValidator = wfValidator;
        _taskRegistry = taskRegistry;
        _orch = orch;
    }

    [AllowAnonymous]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/workflows/{id:Guid}", Name = "WorkflowGet")]
    public async Task<ActionResult<WorkflowDto>> GetStateMachine(int org, Guid id) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == id)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {id} not found.");

        return workflow.ToDto();
    }

    [AllowAnonymous]
    [HttpPut("/api/v{apiVersion:apiVersion}/orgs/{org:int}/workflows/{id:Guid}", Name = "WorkflowUpdate")]
    public async Task<ActionResult<WorkflowDto>> PutStateMachine(int org, Guid id, [Required]WorkflowCreateDto dto) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == id)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {id} not found.");

        workflow.Name = dto.Name;
        workflow.Definition = WorkflowDefinition.FromJson(dto.Definition);
        await _db.SaveChangesAsync();

        return workflow.ToDto();
    }

    [AllowAnonymous]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/workflows", Name = "WorkflowCreate")]
    public async Task<ActionResult<bool>> PostStateMachine(int org, [Required]WorkflowCreateDto dto) {

        Console.WriteLine(dto.Dump());

        var definition = WorkflowDefinition.FromJson(dto.Definition);
        var validation = _wfValidator.Validate(definition);

        var workflow = new Workflow() {
            OrgId = org,
            Name = dto.Name,
            Definition = definition
        };

        _db.Add(workflow);
        await _db.SaveChangesAsync();

        return true;
    }

    [AllowAnonymous]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/workflows/{id:Guid}/executions", Name = "ExecutionCreate")]
    public async Task<ActionResult<ExecutionDto>> CreateExecution(int org, Guid id) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == id)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {id} not found.");

        Console.WriteLine(workflow.Dump());

        var execution = new Execution(org, workflow);
        execution.Run();

        _db.Add(execution);
        await _db.SaveChangesAsync();

        return execution.ToDto();
    }

    [AllowAnonymous]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/executions/{id:guid}", Name = "ExecutionGet")]
    public async Task<ActionResult<ExecutionDto>> GetExecution(int org, Guid id) {
        var execution = await _db.Executions
            .Include(e => e.Workflow)
            .Include(e => e.ExecutionSteps)
            .ThenInclude(e => e.Prompts)
            .Where(e => e.Id == id)
            .FirstAsync();

        var dto = execution.ToDto();
        return dto;
    }

    [AllowAnonymous]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/executions/{executionId:guid}/responses", Name = "ExecutionResponseCreate")]
    public async Task<ActionResult<bool>> PostResponse(int org, Guid executionId, [Required]ResponseCreateDto dto) {
        Console.Write(dto.Dump());
        var execution = await _db.Executions
            .Include(e => e.Workflow)
            .Include(e => e.ExecutionSteps)
            .ThenInclude(e => e.Prompts)
            .Where(e => e.Id == executionId)
            .FirstAsync();
        execution.Init();
        Console.WriteLine(execution.Dump());

        execution.Respond(dto.State, dto.Prompt, dto.GetValue());
        execution.Run();

        await _db.SaveChangesAsync();

        return true;
    }

    [AllowAnonymous]
    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/tasks", Name = "TaskList")]
    public async Task<ActionResult<List<TaskDto>>> ListTasks(int org) {
        var tasks = await _taskRegistry.ListTasksAsync();
        return tasks.Select(t => new TaskDto() {
            Name = t.Name,
            PropSchema = JsonSerializer.Serialize(t.PropSchema)
        }).ToList();
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/executions/{id:Guid}/attachments", Name="ExecutionAttachmentCreate")]
    public async Task<ActionResult<FileInfoDto>> CreateAttachment(
        [FromRoute][Required]Guid id,
        [FromHeader]FileCreateDto dto)
    {
        return await _CreateStepAttachment(dto, id, null);
    }

    [FileUpload]
    [HttpPost("/api/v{apiVersion:apiVersion}/orgs/{org:int}/executions/{executionId:Guid}/steps/{stepId:Guid}/attachments", Name="ExecutionStepAttachmentCreate")]
    public async Task<ActionResult<FileInfoDto>> CreateStepAttachment(
        [FromRoute][Required]Guid executionId,
        [FromRoute][Required]Guid stepId,
        [FromHeader]FileCreateDto dto)
    {
        return await _CreateStepAttachment(dto, executionId, stepId);
    }

    [HttpGet("/api/v{apiVersion:apiVersion}/orgs/{org:int}/executions/{executionId:Guid}/steps/{stepId:Guid}/attachments", Name="ExecutionStepAttachmentList")]
    public async Task<ActionResult<List<ExecutionAttachmentDto>>> ListStepAttachments(
        [FromRoute][Required]int org,
        [FromRoute][Required]Guid executionId,
        [FromRoute][Required]Guid stepId)
    {
        var authRes = await _auth.AuthorizeAsync(User, org, DocOperations.Read);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        var attachments = await _db.ExecutionAttachments
            .Where(a => a.OrgId == org && a.ExecutionId == executionId && a.StepId == stepId)
            .Include(a => a.File).ToListAsync();

        return attachments.Select(a => {
            var downloadUrl = _linkGen.GetUriByAction(
                controller: "Files",
                action: nameof(FilesController.GetFile),
                values: new {id = a.FileId}
            )!.ToString();

            return ExecutionAttachmentDto.FromEntity(a, downloadUrl);
        }).ToList();
    }

    private async Task<ActionResult<FileInfoDto>> _CreateStepAttachment(FileCreateDto dto, Guid executionId, Guid? stepId = null) {
        var authRes = await _auth.AuthorizeAsync(User, dto.Org, DocOperations.Update);
        if (!authRes.Succeeded) return Forbid();

        var userId = _userM.GetUserId(User);
        if (userId is null) return Unauthorized();

        var executionExists = await _db.Executions.Where(
            e => e.OrgId == dto.Org &&
            e.Id == executionId
        ).AnyAsync();
        if (!executionExists) return BadRequest();

        if (stepId is not null) {
            var stepExists = await _db.ExecutionSteps.Where(
                s => s.OrgId == dto.Org &&
                s.ExecutionId == executionId &&
                s.Id == stepId
            ).AnyAsync();

            if (!stepExists) return BadRequest();
        }

        var exAttachment = await _orch.CreateExecutionAttachment(Guid.Parse(userId), dto, Request.BodyReader, executionId, stepId);
        var file = exAttachment.File;

        var link = _linkGen.GetUriByAction(
            controller: "Files",
            action: nameof(FilesController.GetFile),
            values: new {id = file.Id}
        );

        if (link == null) return BadRequest();

        return Ok(new FileInfoDto {
            Id = file.Id,
            MediaType = file.MediaType,
            FileName = file.FileName,
            Length = file.Length,
            Url = link.ToString(),
        });
    }
}

public record TaskDto {
    [Required]public required string Name { get; init; }
    public string? PropSchema { get; init; }
}