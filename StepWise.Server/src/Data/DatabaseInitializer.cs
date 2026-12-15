using Microsoft.EntityFrameworkCore;

using StepWise.Data.Models;
using StepWise.Search;
using StepWise.Services;
using StepWise.Data.Interceptors;

namespace StepWise.Data;

internal static class DatabaseInitializer {
    public static async Task FirstRun(StepWiseDbContext db, OrganizationService organizations) {
        await using var tx = await db.Database.BeginTransactionAsync();
        var system = await db.SWSystem.TagWith(UpdateTags.ForUpdate).FirstOrDefaultAsync();
        if (system is null) throw new Exception("System table is empty!");
        if (system.IsInitialized) return;
        await db.SeedSearchAsync();
        await organizations.CreateOrg(new() { Name = "Default", Key = "default" });
        system.IsInitialized = true;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

}
