using System.Globalization;
using EFCore.NamingConventions.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

public sealed class PostgresSnakeCaseConvention
    : IModelFinalizingConvention
{
    private readonly SnakeCaseNameRewriter _rewriter =
        new(CultureInfo.InvariantCulture);

    public void ProcessModelFinalizing(
        IConventionModelBuilder modelBuilder,
        IConventionContext<IConventionModelBuilder> context)
    {
        // Use mutable metadata because the original implementation rewrote
        // explicitly configured names as well as convention-generated names.
        var model = (IMutableModel)modelBuilder.Metadata;
        var entityTypes = model.GetEntityTypes().ToList();

        RewriteTableNames(entityTypes);
        RewriteColumnNames(entityTypes);
        RewriteKeys(entityTypes);
        RewriteForeignKeys(entityTypes);
        RewriteIndexes(entityTypes);
    }

    private void RewriteTableNames(
        IReadOnlyCollection<IMutableEntityType> entityTypes)
    {
        foreach (var entityType in entityTypes)
        {
            /*
             * TPH:
             *   Only the hierarchy root owns the physical table.
             *   Derived entities must not receive an explicit table name.
             *
             * TPT:
             *   Every type has its own table, so derived entities are rewritten.
             *
             * TPC:
             *   Every concrete type has its own table. Abstract types normally
             *   have no table, and GetTableName() returns null for them.
             */
            if (IsTphDerivedType(entityType))
                continue;

            var tableName = entityType.GetTableName();

            if (tableName is not null)
                entityType.SetTableName(Rewrite(tableName));
        }
    }

    private void RewriteColumnNames(
        IReadOnlyCollection<IMutableEntityType> entityTypes)
    {
        foreach (var entityType in entityTypes)
        {
            // GetDeclaredProperties prevents inherited properties from being
            // processed repeatedly through every derived entity.
            foreach (var property in entityType.GetDeclaredProperties())
            {
                /*
                 * A property can be mapped to more than one table, especially
                 * with TPT, TPC, or entity/table splitting.
                 */
                var mappedTables = property
                    .GetMappedStoreObjects(StoreObjectType.Table)
                    .ToList();

                foreach (var table in mappedTables)
                {
                    var columnName = property.GetColumnName(table);

                    if (columnName is not null)
                    {
                        property.SetColumnName(
                            Rewrite(columnName),
                            table);
                    }
                }

                // Upsert reads the default name without a store object identifier.
                // Set it after table overrides so their original mappings stay intact.
                var defaultColumnName = property.GetColumnName();
                if (defaultColumnName is not null)
                    property.SetColumnName(Rewrite(defaultColumnName));
            }
        }
    }

    private void RewriteKeys(
        IReadOnlyCollection<IMutableEntityType> entityTypes)
    {
        foreach (var entityType in entityTypes)
        {
            foreach (var key in entityType.GetDeclaredKeys())
            {
                var name = key.GetName();

                if (name is not null)
                    key.SetName(Rewrite(name));
            }
        }
    }

    private void RewriteForeignKeys(
        IReadOnlyCollection<IMutableEntityType> entityTypes)
    {
        foreach (var entityType in entityTypes)
        {
            foreach (var foreignKey in entityType.GetDeclaredForeignKeys())
            {
                var name = foreignKey.GetConstraintName();

                if (name is not null)
                    foreignKey.SetConstraintName(Rewrite(name));
            }
        }
    }

    private void RewriteIndexes(
        IReadOnlyCollection<IMutableEntityType> entityTypes)
    {
        foreach (var entityType in entityTypes)
        {
            foreach (var index in entityType.GetDeclaredIndexes())
            {
                var name = index.GetDatabaseName();

                if (name is not null)
                    index.SetDatabaseName(Rewrite(name));
            }
        }
    }

    private static bool IsTphDerivedType(
        IReadOnlyEntityType entityType)
    {
        if (entityType.BaseType is null)
            return false;

        var rootType = entityType.GetRootType();

        // TPH is EF Core's default when no mapping strategy is explicitly set.
        var mappingStrategy =
            rootType.GetMappingStrategy()
            ?? RelationalAnnotationNames.TphMappingStrategy;

        return mappingStrategy ==
               RelationalAnnotationNames.TphMappingStrategy;
    }

    private string Rewrite(string name) =>
        _rewriter.RewriteName(name);
}
