namespace Nereyiz.Api.Tests;

// Tarayıcı, başka bir sitedeki sayfanın API'ye istek atmasından önce "izin var mı?" diye sorar (preflight).
[Collection("api")]
public class CorsTests : ApiTestBase
{
    public CorsTests(ApiCollectionFixture fixture) : base(fixture)
    {
    }

    private async Task<HttpResponseMessage> PreflightAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/runs");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return await Client.SendAsync(request);
    }

    [Fact]
    public async Task GameSite_IsAllowed()
    {
        var response = await PreflightAsync("https://ozkurtselcuk.github.io");

        Assert.Equal("https://ozkurtselcuk.github.io",
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task OtherSite_IsNotAllowed()
    {
        var response = await PreflightAsync("https://example.com");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
