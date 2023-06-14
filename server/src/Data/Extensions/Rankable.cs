using LexoAlgorithm;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Extensions;

public interface IRankContainer {
    public Guid Id { get; }
}

public interface IRankableDbContext<T> where T : class, IRankContainer {
    public DbSet<T> RankContainers { get; }
}

public interface IRankable {
    public string Rank { get; set; }
    public Guid RankContainerId { get; set; }
}

public static class RankableExtensions {
    public static async Task<string?> NextRankAsync<TDb>(this IRankableDbContext<TDb> db, DbSet<IRankable> set, Guid containerKey) where TDb : class, IRankContainer {
        var container = await db.RankContainers
            .TagWith("ForUpdate")
            .Where(r => r.Id == containerKey)
            .FirstOrDefaultAsync();

        var lastItem = await set
            .Where(r => r.RankContainerId == containerKey)
            .OrderByDescending(r => r.Rank)
            .FirstOrDefaultAsync();

        var lastRank = lastItem is null ? LexoRank.Min() : LexoRank.Parse(lastItem.Rank);

        return lastRank.GenNext().ToString();
    }

    public static async Task<string?> RankAfterAsync<TDb>(this IRankableDbContext<TDb> db, DbSet<IRankable> set, Guid containerKey, string pivot) where TDb : class, IRankContainer {
        var container = await db.RankContainers.TagWith("ForUpdate").Where(r => r.Id == containerKey).FirstOrDefaultAsync();

        if (container is null) return null;

        var lastItem = await set
            .TagWith("ForUpdate")
            .Where(r => r.RankContainerId == containerKey)
            .Where(r => r.Rank.CompareTo(pivot) > 0 || r.Rank == pivot)
            .OrderBy(r => r.Rank)
            .Take(2)
            .ToListAsync();

        // Pivot is last item
        if (lastItem.Count == 1 && lastItem[0].Rank == pivot) {
            return LexoRank.Parse(lastItem[0].Rank).GenNext().ToString();
        }

        // Place between pivot and next item
        if (lastItem.Count == 2 && lastItem[0].Rank == pivot) {
            var start = LexoRank.Parse(lastItem[0].Rank);
            var end = LexoRank.Parse(lastItem[1].Rank);
            return start.Between(end).ToString();
        }

        // Pivot was missing
        return null;
    }

    public static async Task<string?> RankBeforeAsync<TDb>(this IRankableDbContext<TDb> db, DbSet<IRankable> set, Guid containerKey, string pivot) where TDb : class, IRankContainer {
        var container = await db.RankContainers.TagWith("ForUpdate").Where(r => r.Id == containerKey).FirstOrDefaultAsync();

        if (container is null) return null;

        var lastItem = await set
            .TagWith("ForUpdate")
            .Where(r => r.RankContainerId == containerKey)
            .Where(r => r.Rank.CompareTo(pivot) < 0 || r.Rank == pivot)
            .OrderByDescending(r => r.Rank)
            .Take(2)
            .ToListAsync();

        // Pivot is the first item so generate rank between pivot and minimum
        if (lastItem.Count == 1 && lastItem[0].Rank == pivot) {
            var start = LexoRank.Min();
            var end = LexoRank.Parse(lastItem[0].Rank);
            return start.Between(end).ToString();
        }

        // Place between pivot and next item
        if (lastItem.Count == 2 && lastItem[0].Rank == pivot) {
            var start = LexoRank.Parse(lastItem[0].Rank);
            var end = LexoRank.Parse(lastItem[1].Rank);
            return start.Between(end).ToString();
        }

        // Pivot was missing
        return null;
    }
}