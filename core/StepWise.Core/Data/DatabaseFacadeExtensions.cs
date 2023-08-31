using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace StepWise.Data.Extensions;

public static class DatabaseFacadeExtensions {
    public static async Task<IDbContextTransaction?> UseExistingOrNewTransaction(this DatabaseFacade db) =>
        db.CurrentTransaction is not null
            ? null
            : await db.BeginTransactionAsync();
}