
using StepWise.Dto;
using StepWise.Orchestration;

namespace StepWise.Executors;

public interface IExecutor {
    public Task Execute(ExecutionStep step);
}