using System.ServiceModel;


namespace StepWise.Services.Interfaces;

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