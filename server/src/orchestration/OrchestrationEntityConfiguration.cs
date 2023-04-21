using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore;

namespace StepWise.Server.Orchestration;

public class OrchestrationEntityConfiguration {
    private void Configure(EntityTypeBuilder<Execution> builder) {
        builder.Ignore(e => e.ExecutionStatesByName);
        builder.Ignore(e => e.Workflow);
    }

    private void Configure(EntityTypeBuilder<ExecutionState> builder) {
        builder.HasKey("Id", "ExecutionId");
        builder
            .HasMany(e => e.BreakPoints)
            .WithOne()
            .HasPrincipalKey("ExecutionId", "Id")
            .HasForeignKey("ExecutionId", "ExecutionStateId");
    }

    private void ConfigureBreakpoint(EntityTypeBuilder<BreakPoint> builder) {
        builder.HasKey("ExecutionId", "State", "Status");
    }

    private void ConfigureExecutionResponse(ModelBuilder builder) {
        builder.Entity<ExecutionResponse>()
            .HasDiscriminator<PromptType>("prompt_type")
            .HasValue<ExecutionResponseBool>(PromptType.Boolean)
            .HasValue<ExecutionResponseText>(PromptType.Text)
            .HasValue<ExecutionResponseNumber>(PromptType.Number);

        builder.Entity<ExecutionResponseBool>()
            .Property(e => e.Value)
            .HasColumnName("bool_value");

        builder.Entity<ExecutionResponseText>()
            .Property(e => e.Value)
            .HasColumnName("text_value");

        builder.Entity<ExecutionResponseNumber>()
            .Property(e => e.Value)
            .HasColumnName("number_value");
    }


    public void Configure(ModelBuilder builder) {
        builder
            .HasPostgresEnum<ExecutionStateStatus>()
            .HasPostgresEnum<ExecutionStatus>()
            .HasPostgresEnum<PromptType>();

        Configure(builder.Entity<Execution>());
        Configure(builder.Entity<ExecutionState>());
        ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureExecutionResponse(builder);
    }
}