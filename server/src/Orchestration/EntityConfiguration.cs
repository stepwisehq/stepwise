using BenchmarkDotNet.Toolchains.Roslyn;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace StepWise.Orchestration;

public class OrchestrationEntityConfiguration {

    private void ConfigureWorkflow(EntityTypeBuilder<Workflow> builder) {
        builder.Property(w => w.Id).ValueGeneratedNever();
    }

    private void ConfigureWorkflowRevision(EntityTypeBuilder<WorkflowRevision> builder) {
        builder.ToTable("wf_revisions");
        builder.HasKey(w => new { w.WorkflowId, w.Revision });
        builder.Property(w => w.Definition)
            .HasColumnType("json")
            .HasConversion(
                v => v.ToJson(),
                v => WorkflowSpec.FromJson(v));
    }

    private void Configure(EntityTypeBuilder<Execution> builder) {
        builder.ToTable("wf_executions");
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Ignore(e => e.CurrentStep);
        builder.Ignore(e => e.StepsByKey);
        // builder
        //     .HasOne(e => e.Output)
        //     .WithOne()
        //     .HasForeignKey<Execution>(e => e.OutputId);
    }

    private void Configure(EntityTypeBuilder<Step> builder) {
        builder.ToTable("wf_steps");
        builder.HasIndex(e => new { e.ExecutionId, e.Key }).IsUnique();
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Spec).HasConversion(
            s => s.ToJson(),
            s => AbstractStepSpec.FromJson(s)
        );
        builder.HasDiscriminator<StepType>("step_type")
            .HasValue<PromptStep>(StepType.Prompt)
            .HasValue<TaskStep>(StepType.Task);
        // builder
        //     .HasMany(e => e.BreakPoints)
        //     .WithOne()
        //     .HasPrincipalKey("ExecutionId", "Id")
        //     .HasForeignKey("ExecutionId", "ExecutionStateId");
    }

    private void Configure(EntityTypeBuilder<ResponseRecord> builder) {
        builder.ToTable("wf_responses");
        builder.HasDiscriminator<PromptType>("response_type")
            .HasValue<AckResponseRecord>(PromptType.Ack)
            .HasValue<ApprovalResponseRecord>(PromptType.Approval);
    }

    // private void ConfigureBreakpoint(EntityTypeBuilder<BreakPoint> builder) {
    //     builder.ToTable("workflow_breakpoints");
    //     builder.HasKey("ExecutionId", "Step", "Status");
    // }

    private void ConfigureExecutionResponse(ModelBuilder builder) {
        builder.Entity<Prompt>()
            .HasIndex(p => new { p.StepId, p.Key }).IsUnique();
        builder.Entity<Prompt>()
            .ToTable("wf_prompts")
            .HasDiscriminator<PromptType>("prompt_type")
            .HasValue<AckPrompt>(PromptType.Ack)
            .HasValue<ApprovalPrompt>(PromptType.Approval);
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
        builder.Entity<TaskStep>()
            .Property(s => s.Parameters)
            .HasColumnType("json");

        Configure(builder.Entity<ResponseRecord>());
        // ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureExecutionResponse(builder);
        builder.Entity<ExecutionData>()
            .ToTable("wf_data")
            .Property(d => d.Data)
                .HasColumnType("json");
    }
}