using Microsoft.EntityFrameworkCore;

namespace StepWise.Secrets;

public static class EntityConfiguration {
    public static void ConfigureSecrets(this ModelBuilder builder) {
        builder.Entity<Secret>()
            .HasIndex(s => new {s.OrgId, s.WorkspaceId, s.Name})
            .IsUnique()
            .AreNullsDistinct(false);
    }
}