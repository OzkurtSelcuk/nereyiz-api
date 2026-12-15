using Nereyiz.Api.Models;

namespace Nereyiz.Api.Tests;

// Birim testleri: veritabanı ya da sunucu gerekmez, yalnızca GameRules sınıfının kurallarını dener.
public class GameRulesTests
{
    // [Theory] + [InlineData]: aynı testi farklı girdilerle birden çok kez çalıştırır.
    [Theory]
    [InlineData("daily", null, null)]
    [InlineData("daily", "flags", "asia")]       // Günlük modda tür ve bölge önemsiz
    [InlineData("typing", "flags", "europe")]
    [InlineData("typing", "capitals", "world")]
    public void IsValid_AcceptsKnownGames(string mode, string? kind, string? region)
    {
        Assert.True(GameRules.IsValid(mode, kind, region));
    }

    [Theory]
    [InlineData("chess", null, null)]            // Bilinmeyen mod
    [InlineData(null, null, null)]
    [InlineData("typing", null, "europe")]       // Tür eksik
    [InlineData("typing", "flags", null)]        // Bölge eksik
    [InlineData("typing", "flags", "mars")]      // Bilinmeyen bölge
    [InlineData("typing", "Flags", "europe")]    // Büyük-küçük harf önemli
    public void IsValid_RejectsUnknownGames(string? mode, string? kind, string? region)
    {
        Assert.False(GameRules.IsValid(mode, kind, region));
    }

    [Fact]
    public void For_Daily_Has10QuestionsAnd30Minutes()
    {
        var rules = GameRules.For(GameRules.Daily, null);

        Assert.Equal(10, rules.TotalQuestions);
        Assert.Equal(1800, rules.TimeLimitSeconds);
        Assert.Equal(1.0, rules.MinSecondsPerAnswer);
    }

    [Theory]
    [InlineData("world", 197, 900)]
    [InlineData("europe", 47, 360)]
    [InlineData("samerica", 12, 180)]
    public void For_Typing_DependsOnRegion(string region, int countries, int timeLimit)
    {
        var rules = GameRules.For(GameRules.Typing, region);

        Assert.Equal(countries, rules.TotalQuestions);
        Assert.Equal(timeLimit, rules.TimeLimitSeconds);
        Assert.Equal(0.5, rules.MinSecondsPerAnswer);
    }

    [Theory]
    [InlineData("Ali", "Ali")]
    [InlineData("  Ayşe Çağ  ", "Ayşe Çağ")]               // Baştaki ve sondaki boşluklar silinir
    [InlineData("abcdefghijklmnopqrst", "abcdefghijklmnopqrst")] // Tam 20 karakter
    public void CleanNickname_TrimsValidNames(string input, string expected)
    {
        Assert.Equal(expected, GameRules.CleanNickname(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("    ")]
    [InlineData("abcdefghijklmnopqrstu")] // 21 karakter
    public void CleanNickname_RejectsEmptyOrLongNames(string? input)
    {
        Assert.Null(GameRules.CleanNickname(input));
    }

    // Türkiye UTC+3: gece yarısı UTC 21:00'e denk gelir.
    [Theory]
    [InlineData("2026-06-01T20:59:59Z", "2026-06-01")]
    [InlineData("2026-06-01T21:00:00Z", "2026-06-02")]
    [InlineData("2026-12-31T21:30:00Z", "2027-01-01")] // Yılbaşı
    public void TodayInTurkey_ChangesAtTurkishMidnight(string utc, string expectedDay)
    {
        var utcNow = DateTime.Parse(utc, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

        Assert.Equal(DateOnly.Parse(expectedDay), GameRules.TodayInTurkey(utcNow));
    }
}
