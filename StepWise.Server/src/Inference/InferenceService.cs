using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace StepWise.Inference;

public class InferenceService(IServiceProvider services) {
    public IChatClient GetChatClient(string model) => services.GetRequiredKeyedService<IChatClient>(model.ToLowerInvariant());

    internal static IChatClient CreateChatClient(InferenceOptions options, string modelKey) {
        var model = options.Models[modelKey];
        var connection = options.Connections[model.Connection];
        var client = new OpenAIClient(new ApiKeyCredential(connection.ApiKey ?? "local"),
                new() { Endpoint = connection.Endpoint })
            .GetChatClient(model.ModelId).AsIChatClient();

        return client.AsBuilder().ConfigureOptions(chat => {
            chat.ModelId = model.ModelId;
            chat.Temperature ??= model.Generation.Temperature;
            chat.TopP ??= model.Generation.TopP;
            chat.MaxOutputTokens ??= model.Generation.MaxOutputTokens;
        }).Build();
    }
}
