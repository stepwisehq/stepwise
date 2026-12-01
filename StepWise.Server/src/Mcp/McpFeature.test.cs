using Microsoft.Extensions.Options;
using Xunit;

namespace StepWise.Mcp;

public class McpFeatureTests {
    [Theory]
    [InlineData("Mcp:UserId", "00000000-0000-0000-0000-000000000000")]
    [InlineData("Mcp:OrganizationId", "0")]
    public void Options_EnabledMissingOrInvalidSetting_RejectsConfiguration(string setting, string value) {
        var values = new Dictionary<string, string?> {
            ["Mcp:Enabled"] = "true", ["Mcp:UserId"] = Guid.NewGuid().ToString(),
            ["Mcp:OrganizationId"] = "1",
        };
        values[setting] = value;
        using var provider = new ServiceCollection().AddStepWiseMcp(
            new ConfigurationBuilder().AddInMemoryCollection(values).Build()).BuildServiceProvider();
        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<McpOptions>>().Value);
        Assert.Contains(setting, exception.Message);
    }
}
