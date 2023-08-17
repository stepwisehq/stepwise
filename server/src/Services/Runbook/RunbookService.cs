
using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Prose.Model;

namespace StepWise.Services;

public class RunbookService {
    private readonly DocService _docs;
    private readonly StepWiseDbContext _db;

    public RunbookService(DocService docs, StepWiseDbContext db) {
        _docs = docs;
        _db = db;
    }

    public async Task IndexRunbook(Runbook runbook) {

        string? text = null;

        if (runbook.Doc is not null) {
            var doc = runbook.Doc;
            var schema = await _docs.GetSchemaAsync("v0");
            var node = NodeDto.FromJson(doc.Snapshot.DocJson);
            var docNode = Node.FromJSON(schema, node);
            text = docNode.TextBetween(0, docNode.NodeSize - 2, "\n");
        }

        var fts = new RunbookFts {
            Name = runbook.Name,
            OrgId = runbook.OrgId,
            RunbookId = runbook.Id,
            DocString = text ?? "",
            WorkspaceId = runbook.WorkspaceId,
        };

        await _db.RunbookFts
            .Upsert(fts)
            .On(f => f.RunbookId)
            .WhenMatched(f => new RunbookFts {
                Name = fts.Name,
                OrgId = fts.OrgId,
                RunbookId = fts.RunbookId,
                DocString =  text ?? f.DocString,
                WorkspaceId = fts.WorkspaceId,
            }).RunAsync();
        await _db.SaveChangesAsync();
    }
}