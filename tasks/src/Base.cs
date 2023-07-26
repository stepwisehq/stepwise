namespace StepWise.Orchestration.Tasks;

public interface ITask {
    public Task Execute();
}

public interface IPlugin {
    public PluginDescriptor Descriptor { get; }
}

public record PluginDescriptor (string Name, string Type);