using StepWise.Auth;
using StepWise.ConnectedApps;
using StepWise.Data;
using StepWise.Pages;
using StepWise.Plugins;

namespace StepWise.Startup;

public static class ApplicationInitialization
{
    public static async Task InitializeApplicationAsync(this WebApplication app)
    {
        await app.InitializePluginsAsync();
        await app.InitializeDatabaseAsync();
        await app.InitializeConnectedAppsAsync();
        await app.InitializeDevelopmentUsersAsync();
        await app.InitializeDocumentationAsync();
    }
}
