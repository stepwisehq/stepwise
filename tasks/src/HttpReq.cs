using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace StepWise.Orchestration.Tasks;

public class HttpReqPlugin : IPlugin {
    private static readonly PluginDescriptor _descriptor = new ("HttpReq", "task");
    public PluginDescriptor Descriptor => _descriptor;

    public void Activate(IPluginHost host) {
        host.RegisterTask<HttpReq>("HttpReq");
    }
}

public class HttpReqProps {
    public required string Url { get; init; }
    public string? Match { get; init; }
}

public record TaskContext {
    public JsonElement Props { get; init; }
}

public class HttpReq : ITask {
    private readonly ILogger<HttpReq> _logger;
    private readonly HttpClient _client;

    public HttpReq(ILogger<HttpReq> logger, HttpClient client) {
        _logger = logger;
        _client = client;
    }
    public async Task Execute(TaskContext ctx) {

        var props = ctx.Props.Deserialize<HttpReqProps>()!;

        var resp = await _client.GetAsync(props.Url);

        _logger.LogInformation("HttpReq finished {Url} {Status}", props.Url, resp.StatusCode);

        await Task.CompletedTask;
    }
}