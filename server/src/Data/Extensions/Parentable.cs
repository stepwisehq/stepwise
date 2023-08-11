using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using LinqToDB;
using LinqToDB.EntityFrameworkCore;

using StepWise.Data.Models;

namespace StepWise.Data.Extensions;

public interface IParentable<TId, TPId> {
    public TId Id { get; init; }
    public TPId? ParentId { get; set; }
}

public class ParentableHeirarchy {
    public required int Id { get; init; }
    public int? ParentId { get; set; }
}

public class GenericPHeirarchy<TId, TPId> {
    public required TId Id { get; init; }
    public TPId? ParentId { get; init; }
}

public static class ParentableExtensions {
    public static Task<List<GenericPHeirarchy<int, int?>>> Ancestors<TEntity>(this DbSet<TEntity> set, int id)
    where TEntity : class, IParentable<int, int?>
    => set.AncestorsGeneric<TEntity, int, int?>(id);

    public static Task<List<GenericPHeirarchy<Guid, Guid?>>> Ancestors<TEntity>(this DbSet<TEntity> set, Guid id)
    where TEntity : class, IParentable<Guid, Guid?>
    => set.AncestorsGeneric<TEntity, Guid, Guid?>(id);

    public static async Task<List<GenericPHeirarchy<TId, TPId>>> AncestorsGeneric<TEntity, TId, TPId>(this DbSet<TEntity> set, TId id)
    where TEntity : class, IParentable<TId, TPId>
    {
        var ctx = set.GetService<ICurrentDbContext>().Context;
        var linq2db = ctx.CreateLinqToDBConnection();

        var cte = linq2db.GetCte<GenericPHeirarchy<TId, TPId>>(parentable => {
            return (
                from e in set
                where e.Id!.Equals(id)
                select new GenericPHeirarchy<TId, TPId> {
                    Id = e.Id,
                    ParentId = e.ParentId
                }
            ).Concat(
                from e in set
                from p in parentable.InnerJoin(p => p.ParentId != null && e.Id!.Equals(p.ParentId))
                select new GenericPHeirarchy<TId, TPId> {
                    Id = e.Id,
                    ParentId = e.ParentId
                }
            );
        });

        return await cte.ToListAsyncEF();
    }
}