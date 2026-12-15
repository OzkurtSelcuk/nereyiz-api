using System.Net;

namespace Nereyiz.Api.Tests;

// Entegrasyon testleri: gerçek HTTP istekleri, gerçek controller'lar, gerçek PostgreSQL.
[Collection("api")]
public class RunsTests : ApiTestBase
{
    public RunsTests(ApiCollectionFixture fixture) : base(fixture)
    {
    }

    // ---------- Oyunu başlatma ----------

    [Fact]
    public async Task Start_Daily_ReturnsCreatedWithTodaysDay()
    {
        var response = await StartAsync(new { playerId = NewPlayer(), mode = "daily" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("2026-06-01", json.GetProperty("day").GetString());
        Assert.NotNull(response.Headers.Location); // Yeni kaydın adresi
    }

    [Fact]
    public async Task Start_WithoutPlayer_IsRejected()
    {
        var response = await StartAsync(new { mode = "daily" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("player_required", await ReadErrorAsync(response));
    }

    [Theory]
    [InlineData("chess", null, null, "bad_mode")]
    [InlineData("typing", "flags", "mars", "bad_quiz")]
    [InlineData("typing", null, "asia", "bad_quiz")]
    public async Task Start_InvalidGame_IsRejected(string mode, string? kind, string? region, string error)
    {
        var response = await StartAsync(new { playerId = NewPlayer(), mode, kind, region });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(error, await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Start_DailyTwiceOnSameDay_IsRejected()
    {
        var player = NewPlayer();
        await StartDailyAsync(player);

        var second = await StartAsync(new { playerId = player, mode = "daily" });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("daily_played", await ReadErrorAsync(second));
    }

    [Fact]
    public async Task Start_DailyManyAtOnce_OnlyOneIsAccepted()
    {
        var player = NewPlayer();

        // 20 isteği aynı anda gönder ve hepsinin bitmesini bekle.
        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => StartAsync(new { playerId = player, mode = "daily" })));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.All(responses.Where(r => r.StatusCode != HttpStatusCode.Created),
            r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
    }

    [Fact]
    public async Task Start_MoreThan15InAMinute_IsLimited_ThenAllowedAgain()
    {
        var player = NewPlayer();
        for (var i = 0; i < 15; i++)
        {
            await StartTypingAsync(player);
        }

        var sixteenth = await StartAsync(new { playerId = player, mode = "typing", kind = "flags", region = "asia" });
        Assert.Equal(HttpStatusCode.TooManyRequests, sixteenth.StatusCode);
        Assert.Equal("too_many_runs", await ReadErrorAsync(sixteenth));

        Clock.Advance(TimeSpan.FromSeconds(61)); // Bir dakika geçti

        var later = await StartAsync(new { playerId = player, mode = "typing", kind = "flags", region = "asia" });
        Assert.Equal(HttpStatusCode.Created, later.StatusCode);
    }

    // ---------- Oyunu bitirme ----------

    [Fact]
    public async Task Finish_ValidScore_IsSaved()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromSeconds(40));

        var response = await FinishAsync(run, 7);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(40, json.GetProperty("usedSeconds").GetInt32()); // Süreyi sunucu hesapladı
        Assert.False(json.GetProperty("published").GetBoolean());

        var saved = await ReadJsonAsync(await Client.GetAsync($"/runs/{run}"));
        Assert.Equal(7, saved.GetProperty("score").GetInt32());
    }

    [Fact]
    public async Task Finish_TooFast_IsRejected()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromSeconds(9)); // 10 doğru cevap için en az 10 saniye gerekir

        var response = await FinishAsync(run, 10);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("too_fast", await ReadErrorAsync(response));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public async Task Finish_ScoreOutOfRange_IsRejected(int score)
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));

        var response = await FinishAsync(run, score);

        Assert.Equal("bad_score", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Finish_AfterTimeLimit_IsRejected()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(31) + TimeSpan.FromSeconds(1)); // 30 dk + 60 sn paydan fazla

        var response = await FinishAsync(run, 5);

        Assert.Equal("run_expired", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Finish_Typing_UsesRegionRules()
    {
        // Güney Amerika: 12 ülke, cevap başına en az 0,5 saniye → 12 ülke için 6 saniye yeter.
        var run = await StartTypingAsync(NewPlayer(), region: "samerica");
        Clock.Advance(TimeSpan.FromSeconds(6));

        Assert.Equal(HttpStatusCode.OK, (await FinishAsync(run, 12)).StatusCode);
    }

    [Fact]
    public async Task Finish_Twice_IsRejected()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));
        await FinishAsync(run, 3);

        var second = await FinishAsync(run, 3);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("run_finished", await ReadErrorAsync(second));
    }

    [Fact]
    public async Task Finish_ManyAtOnce_OnlyOneIsAccepted()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));

        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => FinishAsync(run, 5)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
    }

    [Fact]
    public async Task Finish_UnknownRun_ReturnsNotFound()
    {
        var response = await FinishAsync(Guid.NewGuid(), 1);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- Yayınlama ----------

    [Fact]
    public async Task Finish_WithNickname_PublishesTrimmedName()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));

        var response = await FinishAsync(run, 4, "  Ayşe  ");

        Assert.True((await ReadJsonAsync(response)).GetProperty("published").GetBoolean());
        var saved = await ReadJsonAsync(await Client.GetAsync($"/runs/{run}"));
        Assert.Equal("Ayşe", saved.GetProperty("nickname").GetString());
    }

    [Fact]
    public async Task Finish_ZeroScoreWithNickname_IsNotPublished()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));

        var response = await FinishAsync(run, 0, "Sıfır");

        Assert.False((await ReadJsonAsync(response)).GetProperty("published").GetBoolean());
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("abcdefghijklmnopqrstu")] // 21 karakter
    public async Task Finish_BadNickname_IsRejected(string nickname)
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));

        var response = await FinishAsync(run, 3, nickname);

        Assert.Equal("bad_nickname", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Publish_AfterFinish_Works_OnlyOnce()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));
        await FinishAsync(run, 6);

        var first = await PublishAsync(run, "Veli");
        var second = await PublishAsync(run, "Veli");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("already_published", await ReadErrorAsync(second));
    }

    [Fact]
    public async Task Publish_UnfinishedRun_IsRejected()
    {
        var run = await StartDailyAsync(NewPlayer());

        var response = await PublishAsync(run, "Erken");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("run_not_finished", await ReadErrorAsync(response));
    }

    [Fact]
    public async Task Publish_MoreThanAnHourLater_IsRejected()
    {
        var run = await StartDailyAsync(NewPlayer());
        Clock.Advance(TimeSpan.FromMinutes(1));
        await FinishAsync(run, 6);
        Clock.Advance(TimeSpan.FromMinutes(61));

        var response = await PublishAsync(run, "Geç");

        Assert.Equal("run_expired", await ReadErrorAsync(response));
    }
}
