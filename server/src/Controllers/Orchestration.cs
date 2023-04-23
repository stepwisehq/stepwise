using System.ComponentModel.DataAnnotations;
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
[ProducesResponseType(typeof(WorkflowDefinition), 200)]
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
    [HttpPost("/api/orgs/{org:int}/workflows", Name = "WorkflowCreate")]
    public async Task<ActionResult<bool>> PostStateMachine(int org, WorkflowCreateDto dto) {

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
    public async Task<ActionResult<bool>> PostExecution(int org, Guid id) {
        var workflow = await _db.Workflows.Where(w => w.Id == id).OrderByDescending(w => w.Revision).FirstAsync();

        Console.WriteLine(workflow.Dump());

        var execution = new Execution(org, workflow);
        execution.Run();

        _db.Add(execution);
        await _db.SaveChangesAsync();

        return true;
    }
}