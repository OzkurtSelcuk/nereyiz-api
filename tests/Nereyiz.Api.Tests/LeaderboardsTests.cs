using System.Net;
using System.Text.Json;

namespace Nereyiz.Api.Tests;

[Collection("api")]
public class LeaderboardsTests : ApiTestBase
{
    public LeaderboardsTests(ApiCollectionFixture fixture) : base(fixture)
    {
    }

    // Bir oyunu başlatır, verilen süre kadar saati ilerletir ve takma adla bitirir.
    private async Task PlayTypingAsync(Guid player, int score, int seconds, string nickname, string region)
    {
        var run = await StartTypingAsync(player, "capitals", region);
        Clock.Advance(TimeSpan.FromSeconds(seconds));
        var response = await FinishAsync(run, score, nickname);
        response.EnsureSuccessStatusCode();
    }

    private static List<(string Nickname, int Score, int UsedSeconds)> Entries(JsonElement json) =>
        json.GetProperty("entries").EnumerateArray()
            .Select(e => (e.GetProperty("nickname").GetString()!, e.GetProperty("score").GetInt32(), e.GetProperty("usedSeconds").GetInt32()))
            .ToList();

    [Fact]
    public async Task Typing_ShowsEachPlayersBestScore_InCorrectOrder()
    {
        // Okyanusya (14 ülke) yalnızca bu testte kullanılıyor, böylece başka testlerin skorları karışmaz.
        var ali = NewPlayer();
        await PlayTypingAsync(ali, score: 8, seconds: 60, "Ali", "oceania");
        await PlayTypingAsync(ali, score: 5, seconds: 30, "Ali", "oceania");   // Ali'nin daha kötü oyunu
        await PlayTypingAsync(NewPlayer(), score: 8, seconds: 45, "Ayşe", "oceania"); // Aynı skor, daha hızlı
        await PlayTypingAsync(NewPlayer(), score: 10, seconds: 90, "Veli", "oceania");

        var response = await Client.GetAsync("/leaderboards/typing?kind=capitals&region=oceania");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(14, json.GetProperty("total").GetInt32());
        Assert.Equal(
            new List<(string, int, int)> { ("Veli", 10, 90), ("Ayşe", 8, 45), ("Ali", 8, 60) },
            Entries(json));
    }

    [Fact]
    public async Task Typing_DoesNotShowUnpublishedScores()
    {
        var run = await StartTypingAsync(NewPlayer(), "countries", "africa");
        Clock.Advance(TimeSpan.FromMinutes(1));
        await FinishAsync(run, 20); // Takma ad yok → yayınlanmadı

        var json = await ReadJsonAsync(await Client.GetAsync("/leaderboards/typing?kind=countries&region=africa"));

        Assert.Empty(Entries(json));
    }

    [Theory]
    [InlineData("/leaderboards/typing?kind=flags&region=mars")]
    [InlineData("/leaderboards/typing?kind=chess&region=europe")]
    [InlineData("/leaderboards/typing?kind=flags%27%3B%20DROP%20TABLE%20%22GameRuns%22%3B--&region=europe")] // SQL injection denemesi
    public async Task Typing_InvalidBoard_IsRejected(string url)
    {
        var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Daily_ShowsTodaysPublishedScores_InCorrectOrder()
    {
        // Günlük sıralamayı başka testler de dolduruyor; yalnızca bu testin adlarına bakıyoruz.
        var tag = Guid.NewGuid().ToString("N")[..6];
        var slow = await StartDailyAsync(NewPlayer());
        var fast = await StartDailyAsync(NewPlayer());
        var best = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromSeconds(30));
        await FinishAsync(fast, 6, $"hızlı-{tag}");
        Clock.Advance(TimeSpan.FromSeconds(30));
        await FinishAsync(slow, 6, $"yavaş-{tag}");
        await FinishAsync(best, 9, $"en iyi-{tag}");

        var json = await ReadJsonAsync(await Client.GetAsync("/leaderboards/daily?limit=100"));

        Assert.Equal("2026-06-01", json.GetProperty("day").GetString());
        var mine = Entries(json).Where(e => e.Nickname.EndsWith(tag)).Select(e => e.Nickname).ToList();
        Assert.Equal(new List<string> { $"en iyi-{tag}", $"hızlı-{tag}", $"yavaş-{tag}" }, mine);
    }

    [Fact]
    public async Task Daily_OtherDay_IsEmpty()
    {
        var json = await ReadJsonAsync(await Client.GetAsync("/leaderboards/daily?day=2026-05-31"));

        Assert.Empty(Entries(json));
    }
}
