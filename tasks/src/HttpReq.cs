using Microsoft.Extensions.Logging;

namespace StepWise.Orchestration.Tasks;

public class HttpReq : ITask, IPlugin {
    private readonly ILogger<HttpReq> _logger;
    private static readonly PluginDescriptor _descriptor = new ("HttpReq", "task");

    public PluginDescriptor Descriptor => _descriptor;

    public HttpReq(ILogger<HttpReq> logger) {
        _logger = logger;
    }
    public async Task Execute() {
        _logger.LogInformation("HttpReq finished.");
    }
}