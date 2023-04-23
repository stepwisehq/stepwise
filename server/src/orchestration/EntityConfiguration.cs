using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore;

namespace StepWise.Server.Orchestration;

public class OrchestrationEntityConfiguration {

    private void ConfigureWorkflow(EntityTypeBuilder<Workflow> builder) {
        builder.HasKey(w => new { w.Id, w.Revision });
        builder.Property(w => w.Id).ValueGeneratedNever();
        builder.Property(w => w.Definition)
            .HasColumnType("json")
            .HasConversion(
                v => v.ToJson(),
                v => WorkflowDefinition.FromJson(v));
    }

    private void Configure(EntityTypeBuilder<Execution> builder) {
        builder.ToTable("workflow_executions");
        builder.Property(e => e.Id).UseHiLo();
        builder.Ignore(e => e.ExecutionStatesByName);
    }

    private void Configure(EntityTypeBuilder<ExecutionState> builder) {
        builder.ToTable("workflow_execution_states");
        builder.HasKey("Id", "ExecutionId");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder
            .HasMany(e => e.BreakPoints)
            .WithOne()
            .HasPrincipalKey("ExecutionId", "Id")
            .HasForeignKey("ExecutionId", "ExecutionStateId");
    }

    private void ConfigureBreakpoint(EntityTypeBuilder<BreakPoint> builder) {
        builder.ToTable("workflow_breakpoints");
        builder.HasKey("ExecutionId", "State", "Status");
    }

    private void ConfigureExecutionResponse(ModelBuilder builder) {
        builder.Entity<ExecutionResponse>()
            .ToTable("workflow_execution_responses")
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

        ConfigureWorkflow(builder.Entity<Workflow>());
        Configure(builder.Entity<Execution>());
        Configure(builder.Entity<ExecutionState>());
        ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureExecutionResponse(builder);
    }
}