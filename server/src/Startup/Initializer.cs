using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Services.FullTextSearch;

using StepWise.Startup;

public class Initializer {
    public static async Task FirstRun(StepWiseDbContext db) {
        var system = await db.SWSystem.FirstOrDefaultAsync();
        if (system is null) throw new Exception("System table is empty!");
        if (system.IsInitialized) return;
        await using var tx = db.Database.BeginTransaction();
        await SeedData(db);
        system.IsInitialized = true;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static async Task SeedData(StepWiseDbContext db) {
        foreach (var (k, v) in RewriteList.Synonyms) {
            var sub = $"{k}|{v}";
            await db.Database.ExecuteSqlAsync($@"
                INSERT INTO fts_rewrites VALUES
                (to_tsquery('english', {k}), to_tsquery('english', {sub})),
                (to_tsquery('english', {v}), to_tsquery('english', {sub}))
                ON CONFLICT(target) DO UPDATE SET substitute = EXCLUDED.substitute
            ");
        }
    }
}