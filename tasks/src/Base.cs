namespace StepWise.Orchestration.Tasks;

public interface ITask {
    public Task Execute(TaskContext ctx);
}

public interface IPluginHost {
    public void RegisterTask<T>(string name) where T : ITask;
}

public interface IPlugin {
    public PluginDescriptor Descriptor { get; }

    public void Activate(IPluginHost host);
}

public record PluginDescriptor (string Name, string Type);