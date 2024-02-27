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
            .HasValue<InputStep>(StepType.Input)
            .HasValue<TaskStep>(StepType.Task);
        // builder
        //     .HasMany(e => e.BreakPoints)
        //     .WithOne()
        //     .HasPrincipalKey("ExecutionId", "Id")
        //     .HasForeignKey("ExecutionId", "ExecutionStateId");
    }

    // private void Configure(EntityTypeBuilder<ResponseRecord> builder) {
    //     builder.ToTable("wf_responses");
    //     builder.Property(r => r.CreatedAt).HasDefaultValueSql("now()");
    //     builder.HasDiscriminator<InputType>("response_type")
    //         .HasValue<AckResponseRecord>(InputType.Ack)
    //         .HasValue<ApprovalResponseRecord>(InputType.Approval);
    // }

    // private void ConfigureBreakpoint(EntityTypeBuilder<BreakPoint> builder) {
    //     builder.ToTable("workflow_breakpoints");
    //     builder.HasKey("ExecutionId", "Step", "Status");
    // }

    private void ConfigureInputs(ModelBuilder builder) {
        builder.Entity<Input>()
            .HasIndex(p => new { p.StepId, p.Key }).IsUnique();
        builder.Entity<Input>()
            .ToTable("wf_inputs")
            .HasDiscriminator<InputType>("input_type")
            .HasValue<BoolInput>(InputType.Boolean)
            .HasValue<StringInput>(InputType.String)
            .HasValue<IntInput>(InputType.Int)
            .HasValue<FloatInput>(InputType.Float);

        builder.Entity<BoolInput>().Property(i => i.Value).HasColumnName("bool_input_value");
        builder.Entity<StringInput>().Property(i => i.Value).HasColumnName("string_input_value");
        builder.Entity<IntInput>().Property(i => i.Value).HasColumnName("int_input_value");
        builder.Entity<FloatInput>().Property(i => i.Value).HasColumnName("float_input_value");
    }


    public void Configure(ModelBuilder builder) {
        builder
            .HasPostgresEnum<StepStatus>()
            .HasPostgresEnum<ExecutionStatus>()
            .HasPostgresEnum<InputType>()
            .HasPostgresEnum<StepType>();

        ConfigureWorkflow(builder.Entity<Workflow>());
        ConfigureWorkflowRevision(builder.Entity<WorkflowRevision>());
        Configure(builder.Entity<Execution>());

        Configure(builder.Entity<Step>());

        // Configure(builder.Entity<ResponseRecord>());
        // ConfigureBreakpoint(builder.Entity<BreakPoint>());
        ConfigureInputs(builder);
        builder.Entity<ExecutionData>()
            .ToTable("wf_data")
            .Property(d => d.Data)
            .HasColumnType("json");
    }
}