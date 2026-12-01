using StepWise.Extensibility;

namespace StepWise.Plugins;

public static class PluginInitialization {
    public static async Task InitializePluginsAsync(this WebApplication app) {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IPluginLoader>().LoadPluginsAsync();
    }
}
