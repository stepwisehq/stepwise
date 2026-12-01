using Microsoft.Extensions.Options;
using Xunit;

namespace StepWise.Search;

public class SearchFeatureTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("not a connection string")]
    public void Registration_Disabled_SkipsConnectionAndInferenceServices(string? connection)
    {
        var configuration = Configuration(false, connection);
        var services = new ServiceCollection().AddStepWiseSearch(configuration);
        using var provider = services.BuildServiceProvider();
        Assert.False(provider.GetRequiredService<IOptions<SearchOptions>>().Value.SemanticEnabled);
        Assert.Null(provider.GetService<OpenAiEmbeddingClient>());
    }

    [Theory]
    [InlineData(null, "required")]
    [InlineData("Endpoint=relative;Model=nomic-ai/nomic-embed-text-v1.5", "HTTP")]
    [InlineData("Endpoint=http://localhost/v1;Model=other", "Model")]
    public void Registration_EnabledInvalidConfiguration_FailsAtStartup(string? connection, string message)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddStepWiseSearch(Configuration(true, connection)));
        Assert.Contains(message, exception.Message);
    }

    private static IConfiguration Configuration(bool enabled, string? connection) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Search:SemanticEnabled"] = enabled.ToString(),
            ["ConnectionStrings:feature-embeddings"] = connection,
        }).Build();
}
