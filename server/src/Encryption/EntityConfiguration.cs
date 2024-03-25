using Microsoft.EntityFrameworkCore;

namespace StepWise.Encryption;

public static class EntityConfiguration {
    public static void ConfigureVariables(this ModelBuilder builder) {
        builder.Entity<RsaKey>().HasIndex(k => k.OrgId).IsUnique(true);
    }
}