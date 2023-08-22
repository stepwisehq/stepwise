
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using StepWise.Data.Models;
using StepWise.Dto;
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

    public async Task<List<RunbookFtsDto>> Search(int org, string search) {
        if (string.IsNullOrEmpty(search)) return new List<RunbookFtsDto>();

        try {
            var tsquery = (await _db.Database.SqlQuery<NpgsqlTsQuery>($@"
                SELECT (ts_rewrite(
                    websearch_to_tsquery('english', {search} ),
                    replace('SELECT target,substitute from fts_rewrites WHERE QUERY::tsquery @> target', 'QUERY', websearch_to_tsquery('english', {search} )::text)
                )::text || ':*')::tsquery;
            ").ToListAsync()).First();

            Console.WriteLine(tsquery);

            var results = await (
                from r in _db.RunbookFts
                where r.OrgId == org && r.SearchVector.Matches(tsquery)
                select new RunbookFtsDto {
                    Name = r.Name,
                    RunbookId = r.RunbookId,
                    Text = tsquery.GetResultHeadline(r.DocString),
                }).Take(10).ToListAsync();

            return results;
        } catch (PostgresException e) {
            // Syntax error
            if (e.SqlState == "42601")
            return new List<RunbookFtsDto>();
            else throw;
        }
    }
}