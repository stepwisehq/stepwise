using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.Schema;
using Json.Schema.Generation;
using Microsoft.Extensions.Logging;

using StepWise.Orchestration.Tasks.Json;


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

public static class HttpReqMethodExtensions {
    public static HttpMethod ToHttpMethod(this HttpReqMethod method) {
        return method switch {
            HttpReqMethod.GET => HttpMethod.Get,
            HttpReqMethod.POST => HttpMethod.Post,
            HttpReqMethod.PUT => HttpMethod.Put,
            HttpReqMethod.DELETE => HttpMethod.Delete,
            HttpReqMethod.HEAD => HttpMethod.Head,
            HttpReqMethod.OPTIONS => HttpMethod.Options,
            HttpReqMethod.TRACE => HttpMethod.Trace
        };
    }
}

public class HttpReqParams {
    [Title("Method"), Default("GET")]
    public required HttpReqMethod Method { get; init; }
    [Title("Target URL")]
    [UIPlaceholder("Url")]
    public required string Url { get; init; }
    [Title("Capture Body")]
    public bool CaptureBody { get; init; }
    [Title("Capture Data")]
    public bool CaptureData { get; init; }
    [Title("Headers")]
    public Dictionary<string, HttpHeaderValues> Headers { get; init; } = new();
    // [Title("Match Regexes")]
    // public List<string> Match { get; init; } = new();

    public static JsonSchema Schema() {
        SchemaKeywordRegistry.Register<UIPlaceholderKeyword>();
        var builder = new JsonSchemaBuilder();
        return builder.FromType<HttpReqParams>(new() {PropertyNameResolver = PropertyNameResolvers.CamelCase}).Build();
    }
}

[Title("Values")]
[UIPlaceholder("Value")]
public class HttpHeaderValues : List<string> {}

public class HttpReqOutput {
    public required int StatusCode { get; init; }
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

        if (props is null) {
            return new TaskResult {
                Error = "StepWise.TaskPropsError",
                Cause = "Unable to deserialize task properties"
            };
        }

        var client = new HttpClient {
            Timeout = TimeSpan.FromSeconds(5),
            MaxResponseContentBufferSize = 500 * 1024,
        };

        try {
            var req = new HttpRequestMessage {
                RequestUri = new Uri(props.Url),
                Method = props.Method.ToHttpMethod(),
            };

            foreach (var (title, values) in props.Headers) {
                values.ForEach(v => req.Headers.Add(title, values));
            }

             using var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
            _logger.LogInformation("HttpReq finished {Url} {Status}", props.Url, resp.StatusCode);

            var respLength = resp.Content.Headers.ContentLength;

            if (respLength > 256000) return new TaskResult {
                Success = false,
                Error = "Http.InvalidResponseLength",
                Cause = $"Response length of {respLength} is invalid or greater than maximum of 250KiB"
            };

            var success = resp.IsSuccessStatusCode;
            string? error = !success ? "Http.StatusCode" : null;
            string? cause = !success ? $"Response status code was {resp.StatusCode}" : null;

            var body = props.CaptureBody ? await resp.Content.ReadAsStringAsync() : null;
            var data = props.CaptureData ? resp.Content.Headers.ContentType?.MediaType switch {
                "application/json" => JsonNode.Parse(await resp.Content.ReadAsStringAsync()),
                _ => null
            } : null;

            var result = new TaskResult {
                Success = success,
                Error = error,
                Cause = cause,
                Data = JsonSerializer.SerializeToNode(new HttpReqOutput {
                    StatusCode = (int)resp.StatusCode,
                    ResponseBody = body,
                    ResponseData = data
                }, JsonOptions.Default)
            };

            return result;

        } catch(HttpRequestException e) {
            return new TaskResult {
                Error = "Http.RequestError",
                Cause = e.Message
            };
        } catch(Exception e) {
            return new TaskResult {
                Error = "StepWise.TaskError",
                Cause = e.Message
            };
        }

        // var req = new HttpRequestMessage {
        //     Method = new HttpMethod(props.Method.ToString()),
        //     RequestUri = new Uri(props.Url),
        // };
        // await client.SendAsync(req);
    }
}