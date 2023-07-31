using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace StepWise.Orchestration;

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
        builder
            .HasOne(e => e.CurrentStep)
            .WithOne()
            .HasForeignKey(nameof(Execution), nameof(Execution.CurrentStepId));
        // builder.Property(e => e.Id).UseHiLo();
        builder.Ignore(e => e.ExecutionStepsByName);
    }

    private void Configure(EntityTypeBuilder<ExecutionStep> builder) {
        builder.ToTable("workflow_execution_steps");
        // builder.HasKey("Id", "ExecutionId");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.HasDiscriminator<StepType>("step_type")
            .HasValue<ExecutionPromptStep>(StepType.Prompt)
            .HasValue<ExecutionTaskStep>(StepType.Task);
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
        builder.Entity<ExecutionPrompt>()
            .ToTable("workflow_execution_prompts")
            .HasDiscriminator<PromptType>("prompt_type")
            .HasValue<ExecutionPromptBool>(PromptType.Boolean)
            .HasValue<ExecutionPromptText>(PromptType.Text)
            .HasValue<ExecutionPromptNumber>(PromptType.Number);

        builder.Entity<ExecutionPromptBool>()
            .Property(e => e.Value)
            .HasColumnName("bool_value");

        builder.Entity<ExecutionPromptText>()
            .Property(e => e.Value)
            .HasColumnName("text_value");

        builder.Entity<ExecutionPromptNumber>()
            .Property(e => e.Value)
            .HasColumnName("number_value");
    }


    public void Configure(ModelBuilder builder) {
        builder
            .HasPostgresEnum<ExecutionStepStatus>()
            .HasPostgresEnum<ExecutionStatus>()
            .HasPostgresEnum<PromptType>()
            .HasPostgresEnum<StepType>();

        ConfigureWorkflow(builder.Entity<Workflow>());
        Configure(builder.Entity<Execution>());
        Configure(builder.Entity<ExecutionStep>());
        ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureExecutionResponse(builder);
    }
}