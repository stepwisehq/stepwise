using System.ServiceModel;

using ProtoBuf.Grpc;

using StepWise.Orchestration.Dto;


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
