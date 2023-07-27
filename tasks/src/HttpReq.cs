using Microsoft.Extensions.Logging;

namespace StepWise.Orchestration.Tasks;

public class HttpReqPlugin : IPlugin {
    private static readonly PluginDescriptor _descriptor = new ("HttpReq", "task");
    public PluginDescriptor Descriptor => _descriptor;

    public void Activate(IPluginHost host) {
        host.RegisterTask<HttpReq>("HttpReq");
    }
}


public class HttpReq : ITask {
    private readonly ILogger<HttpReq> _logger;

    public HttpReq(ILogger<HttpReq> logger) {
        _logger = logger;
    }
    public async Task Execute() {
        _logger.LogInformation("HttpReq finished.");
    }
}