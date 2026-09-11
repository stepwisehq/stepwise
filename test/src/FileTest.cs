using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using StepWise.Dto;

namespace StepWise.Server.Test;

[Collection(ServerIntegrationCollection.Name)]
public class AuthInfoIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public AuthInfoIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAuth_ReturnsPasswordMethod()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/auth");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = Assert.IsType<AuthInfoDto>(await response.Content.ReadFromJsonAsync<AuthInfoDto>());
        Assert.Contains(auth.Methods, method => method.Provider == "Password");
    }
}
