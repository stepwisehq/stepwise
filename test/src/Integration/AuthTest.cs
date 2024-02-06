using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using StepWise.Dto;


namespace StepWise.Server.Test;

public class AuthControllerIntegrationTests : IClassFixture<CustomWebApplicationFactory<Program>>
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public AuthControllerIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PostRegister_WithValidDto_ReturnsTrue()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = "test@example.com",
            Password = "password"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/auth/registration", dto);

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(await response.Content.ReadFromJsonAsync<bool>());
    }

    [Fact]
    public async Task PostRegister_WithInvalidDto_ReturnsUnprocessableEntity()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = "test@example.com",
            Password = ""
        };

        // Act
        var response = await client.PostAsJsonAsync("/auth/registration", dto);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var errorDto = await response.Content.ReadFromJsonAsync<ErrorDto>() ?? throw new Exception("Unable to read json");
        Assert.Equal("Validation failed", errorDto.Message);
        Assert.Equal("RegistrationFailed", errorDto.Code);
        Assert.Single(errorDto.Errors);
        Assert.Equal("Password", errorDto.Errors[0].Property);
        Assert.Equal("Password is required", errorDto.Errors[0].Message);
    }

    [Fact]
    public async Task PostRegister_WithDuplicateEmail_ReturnsUnprocessableEntity()
    {
        // Arrange
        var client = _factory.CreateClient();
        var dto = new AuthRegisterDto
        {
            Email = "test@example.com",
            Password = "password"
        };

        // Act
        var response1 = await client.PostAsJsonAsync("/auth/registration", dto);
        var response2 = await client.PostAsJsonAsync("/auth/registration", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response1.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response2.StatusCode);
        var errorDto = await response2.Content.ReadFromJsonAsync<ErrorDto>() ?? throw new Exception("Unable to read from json");
        Assert.Equal("Registration failed", errorDto.Message);
        Assert.Equal("RegistrationFailed", errorDto.Code);
        Assert.Single(errorDto.Errors);
        Assert.Equal("email", errorDto.Errors[0].Property);
        Assert.Equal("Email already exists", errorDto.Errors[0].Message);
        Assert.Equal("DuplicateUserName", errorDto.Errors[0].Code);
    }
}