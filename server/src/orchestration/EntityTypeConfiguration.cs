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

public class ExecutionPromptEntityTypeConfiguration : IEntityTypeConfiguration<ExecutionPrompt> {
    public void Configure(EntityTypeBuilder<ExecutionPrompt> builder) {
        builder.HasDiscriminator<PromptType>("prompt_type")
            .HasValue<ExecutionPromptBool>(PromptType.Boolean)
            .HasValue<ExecutionPromptText>(PromptType.Text);
    }

    public void Configure(ModelBuilder builder) {
        Configure(builder.Entity<ExecutionPrompt>());
    }
}