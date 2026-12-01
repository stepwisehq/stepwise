using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StepWise.Data.Models;
using StepWise.Dto;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class FileCreateAuthorizationTests(ServerIntegrationFixture fixture)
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
    public async Task PostFile_WithMatchingOrganizationClaim_CreatesFile(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);
        var content = CreateFileContent(out var fileName);

        var response = await client.PostAsync(CreatePath, content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var file = Assert.IsType<FileInfoDto>(await response.Content.ReadFromJsonAsync<FileInfoDto>());
        Assert.Equivalent(new
        {
            Name = fileName,
            MediaType = "text/plain",
            Size = 18L,
        }, file);
        Assert.Equal($"/f/{_authorization.OrganizationAId}/{file.Id}", new Uri(file.Url).AbsolutePath);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        var storedFile = await db.Files.AsNoTracking().SingleAsync(candidate => candidate.Id == file.Id);
        Assert.Equal(_authorization.OrganizationAId, storedFile.OrgId);
        Assert.True(await db.LargeObjects.AnyAsync(blob => blob.Id == file.Id));
    }

    [Theory]
    [MemberData(nameof(UnauthorizedUsers))]
    public async Task PostFile_WithoutMatchingOrganizationClaim_DeniesWithoutCreatingFile(string userProperty)
    {
        var user = _authorization.GetUser(userProperty);
        using var client = _authorization.CreateClient(_factory, user);
        var content = CreateFileContent(out var fileName);
        var countsBefore = await GetStorageCountsAsync();

        var response = await client.PostAsync(CreatePath, content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, countsBefore);
    }

    [Fact]
    public async Task PostFile_Unauthenticated_DeniesWithoutCreatingFile()
    {
        using var client = _factory.CreateClient();
        var content = CreateFileContent(out var fileName);
        var countsBefore = await GetStorageCountsAsync();

        var response = await client.PostAsync(CreatePath, content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertNoStorageSideEffectsAsync(fileName, countsBefore);
    }

    private string CreatePath => $"/api/v1/orgs/{_authorization.OrganizationAId}/files";

    private static ByteArrayContent CreateFileContent(out string fileName)
    {
        fileName = $"authorization-{Guid.NewGuid():N}.txt";
        var content = new ByteArrayContent("authorized content"u8.ToArray());
        content.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Headers.Add("x-sw-filename", fileName);
        return content;
    }

    private async Task<(int Files, int LargeObjects)> GetStorageCountsAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        return (await db.Files.CountAsync(), await db.LargeObjects.CountAsync());
    }

    private async Task AssertNoStorageSideEffectsAsync(
        string fileName,
        (int Files, int LargeObjects) countsBefore)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StepWiseDbContext>();
        Assert.False(await db.Files.AnyAsync(file => file.Name == fileName));
        Assert.Equal(countsBefore.Files, await db.Files.CountAsync());
        Assert.Equal(countsBefore.LargeObjects, await db.LargeObjects.CountAsync());
    }
}
