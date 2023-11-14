using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.Schema;
using Json.Schema.Generation;
using Microsoft.Extensions.Logging;

namespace StepWise.Orchestration.Tasks;


static class JsonOptions {
    public static JsonSerializerOptions Default = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Converters = {
        new JsonStringEnumConverter()
    }};
}

public class HttpReqPlugin : IPlugin {
    private static readonly PluginDescriptor _descriptor = new ("HttpReq", "task");
    public PluginDescriptor Descriptor => _descriptor;

    public void Activate(IPluginHost host) {
        host.RegisterTask<HttpReq>("HttpReq", HttpReqParams.Schema());
    }
}


public enum HttpReqMethod {
    GET,
    POST,
    PUT,
    DELETE,
    HEAD,
    OPTIONS,
    TRACE,
}

public class HttpReqParams {
    [Title("Method"), Default("GET")]
    public required HttpReqMethod Method { get; init; }
    [Title("Target URL")]
    public required string Url { get; init; }
    [Title("Capture Body")]
    public bool CaptureBody { get; init; }
    [Title("Capture Data")]
    public bool CaptureData { get; init; }
    // [Title("Match Regexes")]
    // public List<string> Match { get; init; } = new();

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
    // private readonly HttpClient _client;

    public HttpReq(ILogger<HttpReq> logger) {
        _logger = logger;
        // _client = client;
    }

    public async Task<ITaskResult> Execute(TaskContext ctx) {
        _logger.LogInformation("HttpReq [{TaskId}] starting", ctx.TaskId);
        var props = JsonSerializer.Deserialize<HttpReqParams>(ctx.Props, JsonOptions.Default);

        var client = new HttpClient();

        var resp = await client.GetAsync(props.Url);
        _logger.LogInformation("HttpReq finished {Url} {Status}", props.Url, resp.StatusCode);

        var body = props.CaptureBody ? await resp.Content.ReadAsStringAsync() : null;
        var data = props.CaptureData ? resp.Content.Headers.ContentType?.MediaType switch {
            "application/json" => JsonNode.Parse(await resp.Content.ReadAsStringAsync()),
            _ => null
        } : null;

        // var req = new HttpRequestMessage {
        //     Method = new HttpMethod(props.Method.ToString()),
        //     RequestUri = new Uri(props.Url),
        // };
        // await client.SendAsync(req);

        return new TaskResult {
            Success = true,
            Data = JsonSerializer.SerializeToNode(new HttpReqOutput() {
                ResponseBody = body,
                ResponseData = data
            }, JsonOptions.Default)
        };
    }
}