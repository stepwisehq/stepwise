using Microsoft.EntityFrameworkCore;

namespace StepWise.KeyValueStorage;

public static class KeyValueConfiguration {
    public static void ConfigureKeyValue(this ModelBuilder builder) {
        builder.HasPostgresEnum<KeyValueType>();

        var entity = builder.Entity<KeyValue>();
        entity
            .HasIndex(s => new {s.OrgId, s.WorkspaceId, s.Name, s.Type})
            .IsUnique()
            .AreNullsDistinct(false);
        entity.Property(s => s.Name).HasColumnType("citext").HasMaxLength(64);
        entity.Property(s => s.Value).HasColumnType("bytea").HasMaxLength(Constants.MaxValueBytes);
    }
}