using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore;

namespace StepWise.Server.Orchestration;

public class ExecutionStateEntityTypeConfiguration : IEntityTypeConfiguration<ExecutionState> {
    public void Configure(EntityTypeBuilder<ExecutionState> builder) {
        builder.Ignore(e => e.BreakPoints);
        builder.Ignore(e => e.State);
    }

    public void Configure(ModelBuilder builder) {
        builder
            .HasPostgresEnum<ExecutionStateStatus>()
            .HasPostgresEnum<ExecutionStatus>()
            .HasPostgresEnum<PromptType>();

        Configure(builder.Entity<ExecutionState>());
    }
}

public class ExecutionEntityTypeConfiguration : IEntityTypeConfiguration<Execution> {
    public void Configure(EntityTypeBuilder<Execution> builder) {
        builder.Ignore(e => e.ExecutionStatesByName);
        builder.Ignore(e => e.Workflow);

    }

    public void Configure(ModelBuilder builder) {
        Configure(builder.Entity<Execution>());
    }
}

public class ExecutionPromptEntityTypeConfiguration : IEntityTypeConfiguration<ExecutionResponse<object>> {
    public void Configure(EntityTypeBuilder<ExecutionResponse<object>> builder) {
        builder.HasDiscriminator<PromptType>("prompt_type")
            .HasValue<ExecutionResponseBool>(PromptType.Boolean)
            .HasValue<ExecutionResponseText>(PromptType.Text)
            .HasValue<ExecutionResponseNumber>(PromptType.Number);
    }

    public void Configure(ModelBuilder builder) {
        Configure(builder.Entity<ExecutionResponse<object>>());
    }
}