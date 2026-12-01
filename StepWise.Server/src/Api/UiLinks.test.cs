using Microsoft.Extensions.Options;
using StepWise.Configuration.Options;
using Xunit;

namespace StepWise.Api;

public class UiLinksTests {
    [Theory]
    [InlineData("relative")]
    [InlineData("ftp://ui.example")]
    [InlineData("https://ui.example?query=value")]
    [InlineData("https://ui.example#fragment")]
    public void Options_InvalidUiBaseUrl_RejectsConfiguration(string uiBaseUrl) {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["UiBaseUrl"] = uiBaseUrl }).Build();
        using var provider = new ServiceCollection().Configure<StepWiseOptions>(configuration)
            .AddStepWiseApi().BuildServiceProvider();
        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StepWiseOptions>>().Value);
        Assert.Contains("UiBaseUrl", exception.Message);
    }
}
