using Quartz;

namespace StepWise.Jobs;


public class Test : IJob {
    public async Task Execute(IJobExecutionContext context) {
        Console.WriteLine("Hello from Test job!");
        await Task.CompletedTask;
    }
}