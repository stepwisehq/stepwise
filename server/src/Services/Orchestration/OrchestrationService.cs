using Microsoft.EntityFrameworkCore;

using StepWise.Dto;
using StepWise.Data.Models;
using StepWise.Orchestration;
using StepWise.Services.Storage;
using System.IO.Pipelines;

namespace StepWise.Services;

public class OrchestrationService {
    private readonly StepWiseDbContext _db;
    private readonly FileSystem _fs;

    public OrchestrationService(StepWiseDbContext db, FileSystem fs) {
        _db = db;
        _fs = fs;
    }

    public async Task<Execution> CreateExecution(int orgId, Guid workflowId) {
        var workflow = await _db.WorkflowRevisions
            .Where(w => w.WorkflowId == workflowId)
            .OrderByDescending(w => w.Revision)
            .Take(1)
            .FirstOrDefaultAsync();

        if (workflow is null) throw new Exception($"Workflow {workflowId} not found.");

        Console.WriteLine(workflow.Dump());

        var execution = new Execution(orgId, workflow);
        execution.Run();

        _db.Add(execution);
        await _db.SaveChangesAsync();

        return execution;
    }

    public async Task<ExecutionAttachment> CreateExecutionAttachment(Guid userId, int orgId, FileCreateDto dto, PipeReader reader, Guid executionId, Guid? stepId = null) {
        await using var tx = await _db.Database.BeginTransactionAsync();


        var prefixKey = stepId is null ? executionId : stepId;

        var name = $"{prefixKey}/{dto.Name}";

        var file = await _fs.SaveAsync(new() {
            OrgId = orgId,
            ContainerName = "execution-attachments",
            Size = dto.ContentLength,
            MediaType = dto.MediaType,
            Name = name,
        }, reader);
        if (file is null) throw new Exception("Failed to save file.");

        var exAttachment = new ExecutionAttachment() {
            Id = Guid.NewGuid(),
            OrgId = file.OrgId,
            AuthorId = userId,
            FileId = file.Id,
            ExecutionId = executionId,
            StepId = stepId,
            File = file,
        };
        _db.Add(exAttachment);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return exAttachment;
    }
}