using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace StepWise.Documents;

internal enum DocumentCommitOutcome
{
    Saved,
    Duplicate,
    Rejected,
    Error,
}

internal static class DocumentTelemetry
{
    public const string Name = "StepWise.Documents";
    public static readonly ActivitySource ActivitySource = new(Name);
    private static readonly Meter Meter = new(Name);
    private static readonly Histogram<double> CommitDuration = Meter.CreateHistogram<double>(
        "stepwise.document.commit.duration",
        unit: "s",
        description: "Server processing duration of a document commit batch.");

    public static void RecordCommit(DocumentCommitOutcome outcome, TimeSpan duration, Activity? activity)
    {
        var outcomeTag = outcome switch {
            DocumentCommitOutcome.Saved => "saved",
            DocumentCommitOutcome.Duplicate => "duplicate",
            DocumentCommitOutcome.Rejected => "rejected",
            DocumentCommitOutcome.Error => "error",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };
        activity?.SetTag("document.commit.outcome", outcomeTag);
        if (outcome is DocumentCommitOutcome.Error or DocumentCommitOutcome.Rejected)
            activity?.SetStatus(ActivityStatusCode.Error);
        CommitDuration.Record(duration.TotalSeconds,
            new KeyValuePair<string, object?>("document.commit.outcome", outcomeTag));
    }
}
