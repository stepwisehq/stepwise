using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using StepWise.Dto;
using StepWise.Services;
using StepWise.Pages;

namespace StepWise.Server.Tests;

[Collection(ServerIntegrationCollection.Name)]
public class PageLinksTests(ServerIntegrationFixture fixture) {
    [Theory]
    [InlineData(null, "https://api.example:8443/application")]
    [InlineData("https://ui.example/stepwise/", "https://ui.example/stepwise")]
    [InlineData("https://ui.example/", "https://ui.example")]
    [InlineData("https://ui.example/team%20space/", "https://ui.example/team%20space")]
    public async Task GetUrl_NamedPageRoute_UsesRequestBaseOrConfiguredUiBase(string? uiBaseUrl, string expectedBase) {
        await using var factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["UiBaseUrl"] = uiBaseUrl })));
        await using var scope = factory.Services.CreateAsyncScope();
        var http = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var previousContext = http.HttpContext;
        http.HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.HttpContext.Request.Scheme = "https";
        http.HttpContext.Request.Host = new("api.example", 8443);
        http.HttpContext.Request.PathBase = "/application";
        var page = new PageFtsDto {
            OrgId = 7, WorkspaceId = 8, PageId = Guid.CreateVersion7(),
            Name = "Recovery", Text = "", IsRunbook = false,
        };
        try {
            var pages = scope.ServiceProvider.GetRequiredService<PageService>();
            var url = pages.GetUrl(page.OrgId, page.WorkspaceId, page.PageId);
            Assert.Equal(new Uri($"{expectedBase}/7/8/{page.PageId}"), url);
            var importPath = PagesFeature.PageViewPath(uiBaseUrl is null ? null : new Uri(uiBaseUrl), page.OrgId, page.WorkspaceId, page.PageId);
            Assert.Equal(uiBaseUrl is null ? url.AbsolutePath["/application".Length..] : url.AbsolutePath, importPath);
        }
        finally {
            http.HttpContext = previousContext;
        }
    }
}
