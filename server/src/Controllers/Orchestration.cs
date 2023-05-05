using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.IO;
using StepWise.Server.Orchestration;

namespace StepWise.Controllers;

[ApiController]
public class OrchestrationController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IValidator<WorkflowDefinition> _wfValidator;
    private readonly IAuthorizationService _auth;

    public OrchestrationController (
    StepWiseDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ILogger<OrgsController> logger,
    IValidator<WorkflowDefinition> wfValidator,
    HttpContextLinkGenerator linkGen) {
        _db = db;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _linkGen = linkGen;
        _wfValidator = wfValidator;
    }

    [AllowAnonymous]
    [HttpPost("/api/orgs/{org:int}/workflows/{id:Guid}", Name = "WorkflowGet")]
    public async Task<ActionResult<WorkflowDto>> GetStateMachine(int org, Guid id) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == id)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {id} not found.");

        return WorkflowDto.FromEntity(workflow);
    }

    [AllowAnonymous]
    [HttpPut("/api/orgs/{org:int}/workflows/{id:Guid}", Name = "WorkflowUpdate")]
    public async Task<ActionResult<WorkflowDto>> PutStateMachine(int org, Guid id, [Required]WorkflowCreateDto dto) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == id)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) return NotFound($"Workflow {id} not found.");

        workflow.Name = dto.Name;
        workflow.Definition = WorkflowDefinition.FromJson(dto.Definition);
        await _db.SaveChangesAsync();

        return WorkflowDto.FromEntity(workflow);
    }

    [AllowAnonymous]
    [HttpPost("/api/orgs/{org:int}/workflows", Name = "WorkflowCreate")]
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
    [HttpPost("/api/orgs/{org:int}/workflows/{id:Guid}/executions", Name = "ExecutionCreate")]
    public async Task<ActionResult<ExecutionDto>> PostExecution(int org, Guid id) {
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

        return ExecutionDto.FromEntity(execution);
    }

    [AllowAnonymous]
    [HttpGet("/api/orgs/{org:int}/executions/{id:long}", Name = "ExecutionGet")]
    public async Task<ActionResult<ExecutionDto>> GetExecution(int org, long id) {
        var execution = await _db.Executions
            .Include(e => e.Workflow)
            .Include(e => e.ExecutionStates)
            .ThenInclude(e => e.Prompts)
            .Where(e => e.Id == id)
            .FirstAsync();

        var dto = ExecutionDto.FromEntity(execution);
        return dto;
    }

    [AllowAnonymous]
    [HttpPost("/api/orgs/{org:int}/executions/{executionId:long}/responses", Name = "ExecutionResponseCreate")]
    public async Task<ActionResult<bool>> PostResponse(int org, long executionId, [Required]ResponseCreateDto dto) {
        Console.Write(dto.Dump());
        var execution = await _db.Executions
            .Include(e => e.Workflow)
            .Include(e => e.ExecutionStates)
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
}