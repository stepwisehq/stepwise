using Microsoft.Extensions.Options;

namespace StepWise.Inference;

public class InferenceOptions {
    public Dictionary<string, InferenceConnectionOptions> Connections { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, InferenceModelOptions> Models { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public class InferenceConnectionOptions {
    public string ApiKind { get; set; } = "";
    public Uri? Endpoint { get; set; }
    public string? ApiKey { get; set; }
}

public class InferenceModelOptions {
    public string Connection { get; set; } = "";
    public string ModelId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public InferenceGenerationOptions Generation { get; set; } = new();
}

public class InferenceGenerationOptions {
    public float? Temperature { get; set; }
    public float? TopP { get; set; }
    public int? MaxOutputTokens { get; set; }
}

public class InferenceOptionsValidator : IValidateOptions<InferenceOptions> {
    public ValidateOptionsResult Validate(string? name, InferenceOptions options) {
        List<string> errors = [];
        foreach (var (id, connection) in options.Connections) {
            var path = $"Inference:Connections:{id}";
            if (connection.ApiKind != "OpenAIChatCompletions")
                errors.Add($"{path}:ApiKind must be OpenAIChatCompletions.");
            if (connection.Endpoint is not { IsAbsoluteUri: true, Scheme: "http" or "https" })
                errors.Add($"{path}:Endpoint must be an absolute HTTP(S) URL.");
            if (connection.ApiKey is not null && string.IsNullOrWhiteSpace(connection.ApiKey))
                errors.Add($"{path}:ApiKey must be non-empty when supplied.");
        }
        foreach (var (id, model) in options.Models) {
            var path = $"Inference:Models:{id}";
            if (string.IsNullOrWhiteSpace(model.Connection) || !options.Connections.ContainsKey(model.Connection))
                errors.Add($"{path}:Connection must reference a configured Inference connection.");
            if (string.IsNullOrWhiteSpace(model.ModelId))
                errors.Add($"{path}:ModelId is required.");
            if (string.IsNullOrWhiteSpace(model.DisplayName))
                errors.Add($"{path}:DisplayName is required.");
            if (model.Generation.Temperature is { } temperature && (!float.IsFinite(temperature) || temperature is < 0 or > 2))
                errors.Add($"{path}:Generation:Temperature must be between 0 and 2.");
            if (model.Generation.TopP is { } topP && (!float.IsFinite(topP) || topP is < 0 or > 1))
                errors.Add($"{path}:Generation:TopP must be between 0 and 1.");
            if (model.Generation.MaxOutputTokens is <= 0)
                errors.Add($"{path}:Generation:MaxOutputTokens must be positive.");
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
