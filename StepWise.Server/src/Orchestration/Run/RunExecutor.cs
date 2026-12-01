namespace StepWise.Orchestration;

public class RunEnvironment() {
    public ISecretResolver SecretResolver { get; init; } = new SimpleSecretResolver();
}

public class SimpleSecretResolver(Dictionary<string,string>? secrets = null) : ISecretResolver {
    public Task<Dictionary<string,string>> Fetch(List<string> secretKeys) => Task.FromResult(secrets ?? []);
}

public interface ISecretResolver {
    public Task<Dictionary<string,string>> Fetch(List<string> secretKeys);
}