using System.Net;
using System.Text.Json;

namespace Nereyiz.Api.Tests;

// API belgesi (/openapi/v1.json) ve Swagger sayfası (/swagger) açık olmalı, tüm uç noktaları göstermeli.
[Collection("api")]
public class OpenApiTests : ApiTestBase
{
    private readonly ApiFactory _factory;

    public OpenApiTests(ApiCollectionFixture fixture) : base(fixture)
    {
        _factory = fixture.Factory;
    }

    [Fact]
    public async Task Document_ListsEveryEndpoint()
    {
        using var document = JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();

        Assert.Contains("/runs", paths);
        Assert.Contains("/runs/{id}/finish", paths);
        Assert.Contains("/runs/{id}/publish", paths);
        Assert.Contains("/runs/{id}", paths);
        Assert.Contains("/leaderboards/typing", paths);
        Assert.Contains("/leaderboards/daily", paths);
        Assert.Contains("/health", paths);
    }

    [Fact]
    public async Task Document_DescribesResponseFields()
    {
        using var document = JsonDocument.Parse(await Client.GetStringAsync("/openapi/v1.json"));
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");

        // Cevaplar adı olan tipler olduğu için belgede alanlarıyla birlikte görünür.
        var finish = schemas.GetProperty("FinishRunResponse").GetProperty("properties");
        Assert.True(finish.TryGetProperty("usedSeconds", out _));
        Assert.True(schemas.TryGetProperty("ErrorResponse", out _));
    }

    [Fact]
    public async Task RootAddress_RedirectsToSwagger()
    {
        var client = _factory.CreateClient(new() { AllowAutoRedirect = false });

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/swagger", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task SwaggerPage_IsServed()
    {
        var response = await Client.GetAsync("/swagger/index.html");

        response.EnsureSuccessStatusCode();
        Assert.Contains("swagger", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }
}
