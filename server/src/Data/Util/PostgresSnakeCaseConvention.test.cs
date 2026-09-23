using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using StepWise.Data.Models;
using StepWise.Server.Data.Extensions;
using Xunit;

namespace StepWise.Data;

public class PostgresSnakeCaseConventionTests
{
    [Fact]
    public void RunbookSearchColumns_DefaultAndTableNames_Agree()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(RunbookFts))!;
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());

        Assert.All(entity.GetProperties(), property =>
            Assert.Equal(property.GetColumnName(table), property.GetColumnName()));
        Assert.Equal("runbook_id", entity.FindProperty(nameof(RunbookFts.RunbookId))!.GetColumnName());
    }

    [Fact]
    public void DatabaseModel_NamingConventionChange_RequiresNoMigration()
    {
        using var db = CreateContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    private static StepWiseDbContext CreateContext() => new(
        new DbContextOptionsBuilder<StepWiseDbContext>()
            .UseNpgsql("Host=localhost;Database=unused", options => options.MapStepWiseEnums().UseVector())
            .Options);
}
