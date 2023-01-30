using Microsoft.AspNetCore.SignalR;

namespace StepWise.Hubs;

public class RunbookHub : Hub
{
    private readonly ILogger _logger;
    public RunbookHub(ILogger<RunbookHub> logger)
    {
        _logger = logger;
    }
    public async Task NewMessage(string message) {
        _logger.LogInformation(message);
    }
}