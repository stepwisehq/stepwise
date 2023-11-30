using System.ServiceModel;

using ProtoBuf.Grpc;

using StepWise.Dto;


namespace StepWise.Grpc.Services;


[ServiceContract]
public interface IRunnerService
{
    [OperationContract]
    Task SendTaskSuccess(CallContext context = default);
    [OperationContract]
    Task SendTaskFailure(CallContext context = default);
}