using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;


using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.Dto;
using StepWise.OpenApi;
using StepWise.IO;
using StepWise.Server.Orchestration;
using Workflow = StepWise.Server.Orchestration.Workflow;

namespace StepWise.Controllers;

[ApiController]
[ProducesResponseType(typeof(Workflow), 200)]
public class OrchestrationController : ControllerBase {
    private readonly ILogger<OrgsController> _logger;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    private readonly IAuthorizationService _auth;

    public OrchestrationController (
    StepWiseDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ILogger<OrgsController> logger,
    HttpContextLinkGenerator linkGen) {
        _db = db;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _linkGen = linkGen;
    }


    [HttpPost("/api/orgs/{org:int}/workflows", Name = "WorkflowCreate")]
    public async Task<ActionResult<bool>> PostStateMachine(int org, WorkflowCreateDto dto) {

        Console.WriteLine(dto.Dump());
        
        return true;
    }
    
    [AllowAnonymous]
    [HttpPost("/api/orgs/{org:int}/workflows/{id:int}", Name = "ExecutionCreate")]
    public async Task<ActionResult<bool>> PostExecution(int org, WorkflowCreateDto dto) {
        var workflow = Workflow.FromJson(dto.Definition);
        
        Console.WriteLine(workflow.Dump());
        
        return true;
    }
}