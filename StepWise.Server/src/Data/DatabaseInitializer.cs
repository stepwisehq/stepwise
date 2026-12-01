using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Search;

namespace StepWise.Data;

internal static class DatabaseInitializer {
    public static async Task FirstRun(StepWiseDbContext db) {
        var system = await db.SWSystem.FirstOrDefaultAsync();
        if (system is null) throw new Exception("System table is empty!");
        if (system.IsInitialized) return;
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.SeedSearchAsync();
        system.IsInitialized = true;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

}
