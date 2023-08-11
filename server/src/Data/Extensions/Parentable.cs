using Microsoft.EntityFrameworkCore;
using LinqToDB;
using LinqToDB.EntityFrameworkCore;

using StepWise.Data.Models;

namespace StepWise.Data.Extensions;

public interface IParentable<TEntity, TId, TPId> {
    public TId Id { get; init; }
    public TEntity? Parent { get; set; }
    public TPId? ParentId { get; set; }
}

public class ParentableHeirarchy {
    public required int Id { get; init; }
    public int? ParentId { get; set; }
}

public static class ParentableExtensions {
        public static async Task<List<ParentableHeirarchy>> Ancestors(this DbContext db, DbSet<Runbook> set, int id)
    {
        await using var linq2db = db.CreateLinqToDBConnection();

        var cte = linq2db.GetCte<ParentableHeirarchy>(parentable => {
            return (
                from e in set
                where e.Id.Equals(id)
                select new ParentableHeirarchy {
                    Id = e.Id,
                    ParentId = e.ParentId
                }
            ).Concat(
                from e in set
                from p in parentable.InnerJoin(p => e.Id == p.ParentId)
                select new ParentableHeirarchy {
                    Id = e.Id,
                    ParentId = e.ParentId
                }
            );
        });

        return await cte.ToListAsyncEF();
    }
}