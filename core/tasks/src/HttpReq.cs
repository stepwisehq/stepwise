using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using Json.Schema.Generation;
using Microsoft.Extensions.Logging;

namespace StepWise.Orchestration.Tasks;

public class HttpReqPlugin : IPlugin {
    private static readonly PluginDescriptor _descriptor = new ("HttpReq", "task");
    public PluginDescriptor Descriptor => _descriptor;

    public void Activate(IPluginHost host) {
        host.RegisterTask<HttpReq>("HttpReq", HttpReqParams.Schema());
    }
}

public class HttpReqParams {
    [Title("Target URL")]
    public required string Url { get; init; }
    [Title("Capture Body")]
    public bool CaptureBody { get; init; }
    [Title("Capture Data")]
    public bool CaptureData { get; init; }
    [Title("Match Regexes")]
    public List<string> Match { get; init; } = new();

    public static JsonSchema Schema() {
        var builder = new JsonSchemaBuilder();
        return builder.FromType<HttpReqParams>(new() {PropertyNamingMethod = PropertyNamingMethods.CamelCase});
    }
}

public class HttpReqOutput {
    public string? ResponseBody { get; init; }
    public JsonNode? ResponseData { get; init; }
}

public class HttpReq : ITask {
    private readonly ILogger<HttpReq> _logger;
    private readonly HttpClient _client;

    public HttpReq(ILogger<HttpReq> logger, HttpClient client) {
        _logger = logger;
        _client = client;
    }

    public async Task<TaskResult> Execute(TaskContext ctx) {
        _logger.LogInformation("HttpReq [{TaskId}] starting", ctx.TaskId);
        var props = ctx.Props.Deserialize<HttpReqParams>()!;
        var resp = await _client.GetAsync(props.Url);
        _logger.LogInformation("HttpReq finished {Url} {Status}", props.Url, resp.StatusCode);

        var body = props.CaptureBody ? await resp.Content.ReadAsStringAsync() : null;
        var data = props.CaptureData ? resp.Content.Headers.ContentType?.MediaType switch {
            "application/json" => JsonNode.Parse(await resp.Content.ReadAsStringAsync()),
            _ => null
        } : null;

        return new() {
            Success = true,
            Data = JsonSerializer.SerializeToElement(new HttpReqOutput() {
                ResponseBody = body,
                ResponseData = data
            })
        };
    }
}