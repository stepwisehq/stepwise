using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using StepWise.Dto;
using StepWise.Auth;


namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class AuthControllerIntegrationTests : IAsyncLifetime
{
    private const string RegistrationPath = "/api/v1/auth/registration";
    private readonly CustomWebApplicationFactory<Program> _factory;

    public AuthControllerIntegrationTests(ServerIntegrationFixture fixture)
    {
        _factory = fixture.Factory;
    }

    public async Task InitializeAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var setup = scope.ServiceProvider.GetRequiredService<AuthSetupService>();
        if (await setup.IsRequiredAsync())
        {
            var (_, result) = await setup.CreateAsync(new() { Email = "registration-admin@example.com", Password = "password", ConfirmPassword = "password" });
            Assert.True(result?.Succeeded);
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task PostRegister_WithValidDto_ReturnsTrue()
    {
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = $"valid-{Guid.NewGuid():N}@example.com",
            Password = "password"
        };

        var response = await client.PostAsJsonAsync(RegistrationPath, dto);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
    }

    [Fact]
    public async Task PostRegister_WithInvalidDto_ReturnsUnprocessableEntity()
    {
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = $"invalid-{Guid.NewGuid():N}@example.com",
            Password = ""
        };

        var response = await client.PostAsJsonAsync(RegistrationPath, dto);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var errorDto = await response.Content.ReadFromJsonAsync<ErrorDto>() ?? throw new Exception("Unable to read json");
        Assert.Equivalent(new
        {
            Message = "Validation failed",
            Code = "RegistrationFailed",
            Errors = new[]
            {
                new { Property = "password", Code = "MinimumLengthValidator" }
            }
        }, errorDto);
    }

    [Fact]
    public async Task PostRegister_WithDuplicateEmail_ReturnsUnprocessableEntity()
    {
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = $"duplicate-{Guid.NewGuid():N}@example.com",
            Password = "password"
        };

        var response1 = await client.PostAsJsonAsync(RegistrationPath, dto);
        var response2 = await client.PostAsJsonAsync(RegistrationPath, dto);

        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response2.StatusCode);
        var errorDto = await response2.Content.ReadFromJsonAsync<ErrorDto>() ?? throw new Exception("Unable to read from json");
        Assert.Equivalent(new
        {
            Message = "Registration failed",
            Code = "RegistrationFailed",
            Errors = new[]
            {
                new { Property = "email", Code = "DuplicateUserName" }
            }
        }, errorDto);
    }
}
