using System.ServiceModel;

using ProtoBuf.Grpc;

using StepWise.Dto;
using StepWise.Services;


namespace StepWise.Grpc.Services;

public class RunnerService(OrchestrationService orch) : IRunnerService {
    private readonly OrchestrationService _orch = orch;

    public Task SendTaskSuccess(CallContext context = default) {
        Console.WriteLine("Foo");
        return Task.CompletedTask;
    }
    public Task SendTaskFailure(CallContext context = default) => Task.CompletedTask;
}
