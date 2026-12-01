using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class FileDownloadAuthorizationTests(ServerIntegrationFixture fixture)
{
    private readonly CustomWebApplicationFactory<Program> _factory = fixture.Factory;
    private readonly AuthorizationTestContext _authorization = fixture.Authorization;

    public static TheoryData<string> AuthorizedUsers => new()
    {
        nameof(AuthorizationTestContext.OrganizationAUser),
        nameof(AuthorizationTestContext.BothOrganizationsUser),
    };

    public static TheoryData<string> UnauthorizedUsers => new()
    {
        nameof(AuthorizationTestContext.OrganizationBUser),
        nameof(AuthorizationTestContext.NoOrganizationsUser),
    };

    [Theory]
    [MemberData(nameof(AuthorizedUsers))]
    public async Task GetFile_WithMatchingClaimAndRoute_ReturnsContent(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        var file = await CreateFileAsync(_authorization.OrganizationAUser, _authorization.OrganizationAId);
        using var client = _authorization.CreateClient(_factory, user);

        var response = await client.GetAsync(FilePath(_authorization.OrganizationAId, file.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("authorized content", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [MemberData(nameof(UnauthorizedUsers))]
    public async Task GetFile_WithoutMatchingRouteClaim_DeniesWithoutContent(string userProperty)
    {
        var file = await CreateFileAsync(_authorization.OrganizationAUser, _authorization.OrganizationAId);
        using var client = _authorization.CreateClient(_factory, _authorization.GetUser(userProperty));

        var response = await client.GetAsync(FilePath(_authorization.OrganizationAId, file.Id));

        await AssertDeniedWithoutContentAsync(response, HttpStatusCode.Forbidden, file.Id);
    }

    [Fact]
    public async Task GetFile_Unauthenticated_DeniesWithoutContent()
    {
        var file = await CreateFileAsync(_authorization.OrganizationAUser, _authorization.OrganizationAId);
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(FilePath(_authorization.OrganizationAId, file.Id));

        await AssertDeniedWithoutContentAsync(response, HttpStatusCode.Unauthorized, file.Id);
    }

    [Fact]
    public async Task GetFile_WithForeignFileIdInAuthorizedRoute_ReturnsNotFoundWithoutContent()
    {
        var file = await CreateFileAsync(_authorization.OrganizationBUser, _authorization.OrganizationBId);
        using var client = _authorization.CreateClient(_factory, _authorization.BothOrganizationsUser);

        var response = await client.GetAsync(FilePath(_authorization.OrganizationAId, file.Id));

        await AssertDeniedWithoutContentAsync(response, HttpStatusCode.NotFound, file.Id);
    }

    [Fact]
    public async Task GetFile_WithMissingFileIdInAuthorizedRoute_ReturnsNotFoundWithoutContent()
    {
        var missingFileId = Guid.NewGuid();
        using var client = _authorization.CreateClient(_factory, _authorization.OrganizationAUser);

        var response = await client.GetAsync(FilePath(_authorization.OrganizationAId, missingFileId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await AssertNoFileContentAsync(response);
    }

    private async Task<FileInfoDto> CreateFileAsync(AuthorizationTestUser user, int organizationId)
    {
        using var client = _authorization.CreateClient(_factory, user);
        using var content = new ByteArrayContent("authorized content"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Headers.Add("x-sw-filename", $"download-authorization-{Guid.NewGuid():N}.txt");
        var response = await client.PostAsync($"/api/v1/orgs/{organizationId}/files", content);
        response.EnsureSuccessStatusCode();
        return Assert.IsType<FileInfoDto>(await response.Content.ReadFromJsonAsync<FileInfoDto>());
    }

    private static string FilePath(int organizationId, Guid fileId) => $"/f/{organizationId}/{fileId}";

    private async Task AssertDeniedWithoutContentAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus,
        Guid existingFileId)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        await AssertNoFileContentAsync(response);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.True(await db.Files.AnyAsync(file => file.Id == existingFileId));
        Assert.True(await db.LargeObjects.AnyAsync(blob => blob.Id == existingFileId));
    }

    private static async Task AssertNoFileContentAsync(HttpResponseMessage response)
    {
        Assert.NotEqual("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("authorized content", await response.Content.ReadAsStringAsync());
    }
}
