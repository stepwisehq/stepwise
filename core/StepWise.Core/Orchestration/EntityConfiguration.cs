using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace StepWise.Orchestration;

public class OrchestrationEntityConfiguration {

    private void ConfigureWorkflow(EntityTypeBuilder<Workflow> builder) {
        builder.Property(w => w.Id).ValueGeneratedNever();
    }

    private void ConfigureWorkflowRevision(EntityTypeBuilder<WorkflowRevision> builder) {
        builder.HasKey(w => new { w.WorkflowId, w.Revision });
        builder.Property(w => w.Definition)
            .HasColumnType("json")
            .HasConversion(
                v => v.ToJson(),
                v => WorkflowSpec.FromJson(v));
    }

    private void Configure(EntityTypeBuilder<Execution> builder) {
        builder.ToTable("workflow_executions");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Ignore(e => e.CurrentStep);
        builder.Ignore(e => e.ExecutionStepsByKey);
    }

    private void Configure(EntityTypeBuilder<Step> builder) {
        builder.ToTable("workflow_execution_steps");
        builder.HasIndex(e => new { e.ExecutionId, e.Key }).IsUnique();
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.HasDiscriminator<StepType>("step_type")
            .HasValue<PromptStep>(StepType.Prompt)
            .HasValue<TaskStep>(StepType.Task);
        // builder
        //     .HasMany(e => e.BreakPoints)
        //     .WithOne()
        //     .HasPrincipalKey("ExecutionId", "Id")
        //     .HasForeignKey("ExecutionId", "ExecutionStateId");
    }

    private void ConfigureBreakpoint(EntityTypeBuilder<BreakPoint> builder) {
        builder.ToTable("workflow_breakpoints");
        builder.HasKey("ExecutionId", "Step", "Status");
    }

    private void ConfigureExecutionResponse(ModelBuilder builder) {
        builder.Entity<Prompt>()
            .HasIndex(p => new { p.StepId, p.Key }).IsUnique();
        builder.Entity<Prompt>()
            .ToTable("workflow_execution_prompts")
            .HasDiscriminator<PromptType>("prompt_type")
            .HasValue<AckPrompt>(PromptType.Ack);
            // .HasValue<PromptApproval>(PromptType.Approval)
            // .HasValue<PromptBool>(PromptType.Boolean)
            // .HasValue<PromptText>(PromptType.Text)
            // .HasValue<PromptNumber>(PromptType.Number);

        // builder.Entity<PromptBool>()
        //     .Property(e => e.Value)
        //     .HasColumnName("bool_value");

        // builder.Entity<PromptText>()
        //     .Property(e => e.Value)
        //     .HasColumnName("text_value");

        // builder.Entity<PromptNumber>()
        //     .Property(e => e.Value)
        //     .HasColumnName("number_value");
    }


    public void Configure(ModelBuilder builder) {
        builder
            .HasPostgresEnum<StepStatus>()
            .HasPostgresEnum<ExecutionStatus>()
            .HasPostgresEnum<PromptType>()
            .HasPostgresEnum<StepType>();

        ConfigureWorkflow(builder.Entity<Workflow>());
        ConfigureWorkflowRevision(builder.Entity<WorkflowRevision>());
        Configure(builder.Entity<Execution>());
        Configure(builder.Entity<Step>());
        // ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureExecutionResponse(builder);
    }
}