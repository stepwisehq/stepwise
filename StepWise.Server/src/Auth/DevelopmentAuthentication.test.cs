using Microsoft.Extensions.FileProviders;
using Xunit;

namespace StepWise.Auth;

public class DevelopmentAuthenticationTests
{
    [Fact]
    public void IsAvailable_DevelopmentEnvironment_ReturnsTrue()
    {
        var environment = new TestHostEnvironment(Environments.Development);

        Assert.True(DevelopmentAuthentication.IsAvailable(environment));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Test")]
    public void IsAvailable_NonDevelopmentEnvironment_ReturnsFalse(string environmentName)
    {
        var environment = new TestHostEnvironment(environmentName);

        Assert.False(DevelopmentAuthentication.IsAvailable(environment));
    }

    [Fact]
    public void IsAllowedUser_UnknownId_ReturnsFalse()
    {
        Assert.False(DevelopmentAuthentication.IsAllowedUser(Guid.NewGuid()));
    }

    [Fact]
    public void IsAllowedUser_DefinedUsers_ReturnsTrue()
    {
        Assert.All(
            DevelopmentAuthentication.Users,
            user => Assert.True(DevelopmentAuthentication.IsAllowedUser(user.Id)));
    }

    [Theory]
    [InlineData("https", "stepwise.local:5001", "https://stepwise.local:5001", true)]
    [InlineData("https", "stepwise.local:5001", "https://attacker.example", false)]
    [InlineData("https", "stepwise.local:5001", "http://stepwise.local:5001", false)]
    [InlineData("https", "stepwise.local:5001", "", false)]
    public void IsSameOrigin_RequestOrigin_ExpectedResult(
        string scheme,
        string host,
        string origin,
        bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new(host);
        context.Request.Headers.Origin = origin;

        Assert.Equal(expected, DevelopmentAuthentication.IsSameOrigin(context.Request));
    }

    private class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "StepWise.Server.Tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
