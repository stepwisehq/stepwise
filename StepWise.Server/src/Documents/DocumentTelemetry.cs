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

internal enum DocumentSnapshotOutcome
{
    Success,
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

    private static readonly Histogram<double> SnapshotDuration = Meter.CreateHistogram<double>(
        "stepwise.document.snapshot.duration", unit: "s",
        description: "Server processing duration of an explicit document snapshot attempt.");
    private static readonly Histogram<double> PublishDuration = Meter.CreateHistogram<double>(
        "stepwise.document.publish.duration", unit: "s",
        description: "Server processing duration of a direct document publish attempt.");

    public static void RecordSnapshot(bool markPublished, DocumentSnapshotOutcome outcome, TimeSpan duration, Activity? activity)
    {
        var outcomeTag = outcome switch {
            DocumentSnapshotOutcome.Success => "success",
            DocumentSnapshotOutcome.Error => "error",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };
        var tagName = markPublished ? "document.publish.outcome" : "document.snapshot.outcome";
        activity?.SetTag(tagName, outcomeTag);
        if (outcome is DocumentSnapshotOutcome.Error) activity?.SetStatus(ActivityStatusCode.Error);
        (markPublished ? PublishDuration : SnapshotDuration).Record(duration.TotalSeconds,
            new KeyValuePair<string, object?>(tagName, outcomeTag));
    }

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
