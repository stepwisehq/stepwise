using Microsoft.EntityFrameworkCore;

namespace StepWise.Secrets;

public static class SecretsFeature {
    public static IServiceCollection AddStepWiseSecrets(this IServiceCollection services) {
        services.AddScoped<SecretService>();
        return services;
    }

    public static ModelBuilder ConfigureSecrets(this ModelBuilder builder) {
        var entity = builder.Entity<Secret>();
        entity
            .HasIndex(s => new {s.OrgId, s.WorkspaceId, s.Name})
            .IsUnique()
            .AreNullsDistinct(false);
        entity.Property(s => s.Name).HasColumnType("citext").HasMaxLength(64);
        entity.Property(s => s.Value).HasColumnType("bytea").HasMaxLength(Constants.MaxValueBytes);
        return builder;
    }
}
