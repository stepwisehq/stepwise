
using StepWise.Dto;
using StepWise.Server.Orchestration;

namespace StepWise.Executors;

public interface IExecutor {
    public Task Execute(ExecutionStep step);
}