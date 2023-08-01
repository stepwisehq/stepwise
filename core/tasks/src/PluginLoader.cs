using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Orchestration.Tasks;

public static class PluginServiceExtensions {
    public static IServiceCollection AddStepWisePlugins(this IServiceCollection services) {
        services.AddSingleton(new TaskRegistry());
        services.AddSingleton<StepWise.Orchestration.Tasks.IPluginLoader, PluginHost>();
        services.AddSingleton<IPluginLoader, PluginLoader>();
        services.AddSingleton<IPluginSource>(
            new AssemblyPluginSource(Assembly.GetExecutingAssembly())
        );
        return services;
    }
}

public interface IPluginSource {
    public Task<List<IPlugin>> LoadPluginsAsync();
}

public class AssemblyPluginSource : IPluginSource {
    public Assembly Assembly { get; }

    public AssemblyPluginSource(Assembly assembly) { Assembly = assembly; }

    public Task<List<IPlugin>> LoadPluginsAsync() =>
        Task.FromResult(Assembly
            .GetTypes()
            .Where(type => type.IsAssignableTo(typeof(IPlugin)) && !type.IsInterface && !type.IsAbstract)
            .Select(type => (IPlugin) Activator.CreateInstance(type)!)
            .ToList());
}

public interface IPluginLoader {
    public Task LoadPluginsAsync();
}

public class PluginLoader : IPluginLoader {
    private readonly StepWise.Orchestration.Tasks.IPluginLoader _pluginHost;
    private readonly IEnumerable<IPluginSource> _sources;

    public PluginLoader(StepWise.Orchestration.Tasks.IPluginLoader pluginHost, IEnumerable<IPluginSource> sources) {
        _pluginHost = pluginHost;
        _sources = sources.ToList();
    }

    public async Task LoadPluginsAsync() {
        foreach (var source in _sources) {
            var plugins = await source.LoadPluginsAsync();
            foreach (var plugin in plugins) {
                plugin.Activate(_pluginHost);
            }
        }
    }
}