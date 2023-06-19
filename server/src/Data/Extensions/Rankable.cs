using LexoAlgorithm;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Extensions;

public interface IRankContainer {
    public Guid Id { get; }
    public string Max { get; }
    public string Min { get; }
}

public interface IRankableDbContext<T> where T : class, IRankContainer {
    public DbSet<T> ItemContainers { get; }
}

public interface IRankable {
    public string? Rank { get; set; }
    public Guid RankContainerId { get; set; }
}

public static class RankableExtensions {
    public static async Task<string?> PreviousRankAsync<TDb>(
        this IRankableDbContext<TDb> db,
        DbSet<IRankable> set,
        Guid containerKey) where TDb : class, IRankContainer
    {
        var container = await db.ItemContainers
            .TagWith("ForUpdate")
            .Where(r => r.Id == containerKey)
            .FirstOrDefaultAsync();

        var firstItem = await set
            .Where(r => r.RankContainerId == containerKey)
            .OrderByDescending(r => r.Rank)
            .FirstOrDefaultAsync();

        var lastRank = firstItem is null ? LexoRank.Middle() : LexoRank.Parse(firstItem.Rank);

        return lastRank.GenPrev().ToString();
    }

    public static async Task<string?> NextRankAsync<TDb, TEntity>(
        this IRankableDbContext<TDb> db,
        DbSet<TEntity> set,
        Guid containerKey)
        where TDb : class, IRankContainer
        where TEntity : class, IRankable
    {
        var container = await db.ItemContainers
            .TagWith("ForUpdate")
            .Where(r => r.Id == containerKey)
            .FirstOrDefaultAsync();

        var lastItem = await set
            .Where(r => r.RankContainerId == containerKey)
            .OrderByDescending(r => r.Rank)
            .FirstOrDefaultAsync();

        var lastRank = lastItem is null ? LexoRank.Middle() : LexoRank.Parse(lastItem.Rank);

        return lastRank.GenNext().ToString();
    }

    public static async Task<string?> RankAfterAsync<TDb>(
        this IRankableDbContext<TDb> db,
        DbSet<IRankable> set,
        Guid containerKey, IRankable pivot) where TDb : class, IRankContainer
    {
        return await db.RankAfterAsync(set, containerKey, pivot.Rank);
    }

    public static async Task<string?> RankAfterAsync<TDb>(
        this IRankableDbContext<TDb> db,
        DbSet<IRankable> set,
        Guid containerKey, string pivot) where TDb : class, IRankContainer
    {
        var container = await db.ItemContainers.TagWith("ForUpdate").Where(r => r.Id == containerKey).FirstOrDefaultAsync();

        if (container is null) return null;


        var nextRank = LexoRank.Parse(pivot).GenNext().ToString();

        var lastItem = await set
            .TagWith("ForUpdate")
            .Where(r => r.RankContainerId == containerKey)
            // Select ranks greater than or equal to pivot
            .Where(r => r.Rank!.CompareTo(pivot) > 0 || r.Rank == pivot)
            // And less than or equal to the next rank
            .Where(r => r.Rank!.CompareTo(nextRank) < 0 || r.Rank == nextRank)
            .OrderBy(r => r.Rank)
            .Take(2)
            .ToListAsync();

        // Next rank is available
        if (lastItem.Count == 1 && lastItem[0].Rank == pivot) {
            return nextRank;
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

    public static IOrderedQueryable<TEntity> OrderByRank<TEntity>(
        this IQueryable<TEntity> queryable
    ) where TEntity : class, IRankable
        => queryable.OrderBy(r => r.Rank);

    public static IOrderedQueryable<TEntity> OrderByRank<TEntity>(
        this DbSet<TEntity> queryable
    ) where TEntity : class, IRankable
        => queryable.OrderBy(r => r.Rank);
}