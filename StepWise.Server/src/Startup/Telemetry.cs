using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using StepWise.Documents;
using StepWise.Pages;
using Serilog;

namespace StepWise.Startup;

public static class TelemetryConfiguration
{
    public static IHostApplicationBuilder AddStepWiseTelemetry(this IHostApplicationBuilder builder)
    {
        var durationBuckets = new ExplicitBucketHistogramConfiguration {
            Boundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10],
        };
        builder.Services.AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .AddSource(DocumentTelemetry.Name)
                .AddSource(PageTelemetry.Name)
                .AddSource("Npgsql"))
            .WithMetrics(metrics => metrics
                .AddMeter(DocumentTelemetry.Name)
                .AddMeter(PageTelemetry.Name)
                .AddView("stepwise.document.commit.duration", durationBuckets)
                .AddView("stepwise.document.snapshot.duration", durationBuckets)
                .AddView("stepwise.document.publish.duration", durationBuckets)
                .AddView("stepwise.page.publish.duration", durationBuckets));

        builder.Services.AddSerilog((services, logging) =>
        {
            logging.ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .WriteTo.Console();

            if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
                return;

            logging.WriteTo.OpenTelemetry(options =>
            {
                options.ResourceAttributes["service.name"] = builder.Environment.ApplicationName;
                options.OnBeginSuppressInstrumentation = SuppressInstrumentationScope.Begin;
            }, name => builder.Configuration[name]);
        }, preserveStaticLogger: true);

        return builder;
    }
}
