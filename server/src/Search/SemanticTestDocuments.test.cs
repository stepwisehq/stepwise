using StepWise.Prose.Model;

using static StepWise.Prose.TestBuilder.Builder;

namespace StepWise.Search;

public static class SemanticTestDocuments
{
    public static Node CreateApiServiceRecoveryRunbook() => doc(
        h1("<titleStart>API Service Recovery<titleEnd>"),
        p(
            "Use this runbook when the public API is unavailable or returning elevated errors. ",
            em("Restore customer traffic"),
            " before investigating secondary symptoms."),
        h2("Prerequisites"),
        ul(
            li(p("Confirm access to the production cluster and incident channel.")),
            li(
                p("Open the ", a(new { href = "https://status.example.test/api" }, "service dashboard"), "."),
                ul(
                    li(p("Check the API error rate.")),
                    li(p("Compare latency across regions."))))),
        h2("Recovery"),
        ol(
            li(p("Acknowledge the incident and assign an owner.")),
            li(p("Drain the unhealthy instance, then restart the API service.")),
            li(p("Verify health checks and restore traffic gradually."))),
        blockquote(p("Caution: do not restart the database during API recovery.")),
        h2("Diagnostics"),
        pre("<diagnosticsStart>curl -fsS https://api.example.test/health\nkubectl get pods -l app=api<diagnosticsEnd>"),
        h2("Troubleshooting"),
        p(
            "If health checks pass but requests still fail, inspect gateway logs.",
            br(),
            "Escalate to the platform owner if errors continue."));
}
