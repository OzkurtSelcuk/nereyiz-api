using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nereyiz.Api.Data;

namespace Nereyiz.Api.Tests;

// Elle ileri sarılabilen saat. Testler "30 dakika geçti" demek için 30 dakika beklemez.
public class FakeClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 6, 1, 9, 0, 0, TimeSpan.Zero); // Türkiye saatiyle 12:00

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

// API'yi bellekte başlatır ve geliştirme veritabanına değil, ayrı bir test veritabanına bağlar.
// Gereken tek şey Docker'daki PostgreSQL'in açık olması (docker compose up -d).
public class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestDatabase =
        "Host=localhost;Port=5432;Database=nereyiz_test;Username=nereyiz;Password=nereyiz_dev";

    public FakeClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", TestDatabase);

        builder.ConfigureServices(services =>
        {
            // Gerçek saati sahte saatle değiştir.
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    // Test veritabanını her test çalıştırmasında sıfırdan kurar: siler, sonra tüm migration'ları uygular.
    // Böylece migration'lar da test edilmiş olur.
    public void ResetDatabase()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureDeleted();
        db.Database.Migrate();
    }
}

// Bu koleksiyondaki test sınıfları aynı API'yi ve aynı saati paylaşır, bu yüzden sırayla çalışır.
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiCollectionFixture>
{
}

public class ApiCollectionFixture : IDisposable
{
    public ApiFactory Factory { get; } = new();

    public ApiCollectionFixture()
    {
        Factory.ResetDatabase();
    }

    public void Dispose() => Factory.Dispose();
}

// Testlerde sık kullanılan istekler.
public abstract class ApiTestBase
{
    protected readonly HttpClient Client;
    protected readonly FakeClock Clock;

    protected ApiTestBase(ApiCollectionFixture fixture)
    {
        Client = fixture.Factory.CreateClient();
        Clock = fixture.Factory.Clock;
    }

    protected static Guid NewPlayer() => Guid.NewGuid();

    protected Task<HttpResponseMessage> StartAsync(object body) => Client.PostAsJsonAsync("/runs", body);

    protected async Task<Guid> StartDailyAsync(Guid player)
    {
        var response = await StartAsync(new { playerId = player, mode = "daily" });
        response.EnsureSuccessStatusCode();
        return await ReadIdAsync(response);
    }

    protected async Task<Guid> StartTypingAsync(Guid player, string kind = "flags", string region = "samerica")
    {
        var response = await StartAsync(new { playerId = player, mode = "typing", kind, region });
        response.EnsureSuccessStatusCode();
        return await ReadIdAsync(response);
    }

    protected Task<HttpResponseMessage> FinishAsync(Guid run, int score, string? nickname = null) =>
        Client.PostAsJsonAsync($"/runs/{run}/finish", new { score, nickname });

    protected Task<HttpResponseMessage> PublishAsync(Guid run, string nickname) =>
        Client.PostAsJsonAsync($"/runs/{run}/publish", new { nickname });

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    protected static async Task<string?> ReadErrorAsync(HttpResponseMessage response) =>
        (await ReadJsonAsync(response)).GetProperty("error").GetString();

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response) =>
        (await ReadJsonAsync(response)).GetProperty("id").GetGuid();
}
