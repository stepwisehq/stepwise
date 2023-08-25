using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Orchestration;

namespace StepWise.Services;

public class OrchestrationService {
    private readonly StepWiseDbContext _db;

    public OrchestrationService(StepWiseDbContext db) {
        _db = db;
    }

    public async Task<Execution> CreateExecution(int orgId, Guid workflowId) {
        var workflow = await _db.Workflows
            .Where(w => w.Id == workflowId)
            .OrderByDescending(w => w.Revision)
            .FirstOrDefaultAsync();

        if (workflow is null) throw new Exception($"Workflow {workflowId} not found.");

        Console.WriteLine(workflow.Dump());

        var execution = new Execution(orgId, workflow);
        execution.Run();

        _db.Add(execution);
        await _db.SaveChangesAsync();

        return execution;
    }


    public async Task CreateExecutionAttachment(Guid executionId, Guid? stepId) {

    }
}