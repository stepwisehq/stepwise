using System.ServiceModel;

using ProtoBuf.Grpc;

using StepWise.Dto;


namespace StepWise.Grpc.Services;

public class RunnerService : IRunnerService {

    public Task SendTaskSuccess(CallContext context = default) {
        Console.WriteLine("Foo");
        return Task.CompletedTask;
    }
    public Task SendTaskFailure(CallContext context = default) => Task.CompletedTask;
}
