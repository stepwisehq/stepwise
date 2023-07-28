using ProtoBuf.Grpc;
using System.Runtime.Serialization;
using System.ServiceModel;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using StepWise.Dto;
using StepWise.Authorization;
using StepWise.Data.Models;
using StepWise.OpenApi;
using StepWise.IO;
using StepWise.Server.Orchestration;

namespace StepWise.Grpc.Services;

[ServiceContract]
public interface IWorkflowService
{
    [OperationContract]
    Task<List<ExecutionDto>> ListExecutions(ListExecutionReq request,
        CallContext context = default);

    [OperationContract]
    Task SendTaskSuccess(SendTaskSuccessReq request, CallContext context = default);
    [OperationContract]
    Task SendTaskFailure(SendTaskFailureReq request, CallContext context = default);
}

public class WorkflowService : IWorkflowService {
    private readonly ILogger<WorkflowService> _logger;
    private readonly HttpContextLinkGenerator _linkGen;
    private readonly StepWiseDbContext _db;
    private readonly UserManager<ApplicationUser> _userM;
    // private readonly IValidator<WorkflowDefinition> _wfValidator;
    private readonly IAuthorizationService _auth;

    public WorkflowService(
    StepWiseDbContext db,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authorizationService,
    ILogger<WorkflowService> logger,
    HttpContextLinkGenerator linkGen) {
        _db = db;
        _userM = userManager;
        _auth = authorizationService;
        _logger = logger;
        _linkGen = linkGen;
    }

    public async Task<List<ExecutionDto>> ListExecutions(ListExecutionReq dto,
        CallContext context = default) {
        var executions = await _db.Executions.Where(e => e.OrgId == dto.OrgId).ToListAsync();

        return executions.Select(e => ExecutionDto.FromEntity(e)).ToList();
    }

    public async Task SendTaskSuccess(SendTaskSuccessReq dto, CallContext context = default) {}

    public async Task SendTaskFailure(SendTaskFailureReq dto, CallContext context = default) {}
}