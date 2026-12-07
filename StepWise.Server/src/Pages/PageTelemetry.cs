using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace StepWise.Pages;

internal enum PagePublishOutcome
{
    Success,
    Error,
}

internal static class PageTelemetry
{
    public const string Name = "StepWise.Pages";
    public static readonly ActivitySource ActivitySource = new(Name);
    private static readonly Meter Meter = new(Name);
    private static readonly Histogram<double> PublishDuration = Meter.CreateHistogram<double>(
        "stepwise.page.publish.duration", unit: "s",
        description: "Server processing duration of a page publish attempt.");

    public static void RecordPublish(PagePublishOutcome outcome, TimeSpan duration, Activity? activity)
    {
        var outcomeTag = outcome switch {
            PagePublishOutcome.Success => "success",
            PagePublishOutcome.Error => "error",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };
        activity?.SetTag("page.publish.outcome", outcomeTag);
        if (outcome is PagePublishOutcome.Error) activity?.SetStatus(ActivityStatusCode.Error);
        PublishDuration.Record(duration.TotalSeconds,
            new KeyValuePair<string, object?>("page.publish.outcome", outcomeTag));
    }
}
