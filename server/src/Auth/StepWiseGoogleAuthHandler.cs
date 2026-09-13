using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.Extensions.Options;

namespace StepWise.Server.Security;

public class StepWiseGoogleHandler : GoogleHandler {
    public StepWiseGoogleHandler(IOptionsMonitor<GoogleOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    { }

    protected override async Task<HandleRequestResult> HandleRemoteAuthenticateAsync() {
        var res = await base.HandleRemoteAuthenticateAsync();
        return res;
    }

    protected override async Task InitializeHandlerAsync() {
        Logger.LogInformation("Overriding initialize");
        await base.InitializeHandlerAsync();
    }
}