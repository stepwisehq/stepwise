using Microsoft.EntityFrameworkCore;
using StepWise.Data.Models;
using StepWise.Services.FullTextSearch;

namespace StepWise.Search;

public static class SearchFeature {
    public static ModelBuilder ConfigureSearch(this ModelBuilder builder) {
        builder.Entity<FtsRewrite>()
            .Property(r => r.Target)
            .HasColumnType("tsquery")
            .HasConversion(
                v => EF.Functions.ToTsQuery(v),
                v => v.ToString());

        builder.Entity<FtsRewrite>()
            .Property(r => r.Substitute)
            .HasColumnType("tsquery")
            .HasConversion(
                v => EF.Functions.ToTsQuery(v),
                v => v.ToString());

        builder.Entity<FtsRewrite>()
            .HasIndex(r => r.Target)
            .HasMethod("GIST");
        return builder;
    }

    public static async Task SeedSearchAsync(this StepWiseDbContext db) {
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
