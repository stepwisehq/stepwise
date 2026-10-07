using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace StepWise.Inference;

public static class InferenceFeature {
    public static IServiceCollection AddStepWiseInference(this IServiceCollection services, IConfiguration configuration) {
        services.AddOptions<InferenceOptions>()
            .Bind(configuration.GetSection("Inference"))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<InferenceOptions>, InferenceOptionsValidator>();
        services.AddSingleton<InferenceService>();

        foreach (var modelSection in configuration.GetSection("Inference:Models").GetChildren()) {
            var modelKey = modelSection.Key;
            services.AddKeyedSingleton<IChatClient>(modelKey.ToLowerInvariant(), (provider, _) =>
                InferenceService.CreateChatClient(provider.GetRequiredService<IOptions<InferenceOptions>>().Value, modelKey));
        }
        return services;
    }
}
