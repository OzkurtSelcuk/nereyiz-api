namespace Nereyiz.Api.Models;

// Bir oyunun kuralları: süre sınırı, en yüksek skor ve cevap başına en kısa süre.
public record RunRules(int TimeLimitSeconds, int TotalQuestions, double MinSecondsPerAnswer);

// Nereyiz'deki oyun modları ve kuralları. (Supabase'deki start_run / finish_run ile aynı.)
public static class GameRules
{
    public const string Daily = "daily";   // Günün 10 sorusu
    public const string Typing = "typing"; // Bir bölgedeki ülkeleri yazma

    public const int MaxRunsPerMinute = 15; // Bir oyuncunun bir dakikada başlatabileceği en fazla oyun
    public const int MaxNicknameLength = 20;
    public static readonly TimeSpan PublishWindow = TimeSpan.FromHours(1); // Bitmiş oyun bu süre içinde yayınlanabilir

    public static readonly string[] Kinds = { "countries", "capitals", "flags" };

    // Bölge → (süre sınırı, ülke sayısı). Oyundaki data/meta.js değişirse burası da güncellenmeli.
    private static readonly Dictionary<string, (int TimeLimit, int Countries)> Regions = new()
    {
        ["world"] = (900, 197),
        ["europe"] = (360, 47),
        ["asia"] = (360, 49),
        ["africa"] = (360, 54),
        ["namerica"] = (300, 23),
        ["samerica"] = (180, 12),
        ["oceania"] = (180, 14),
    };

    private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // Günlük oyunun günü Türkiye saatine göre değişir: gece 00:00'da (UTC 21:00) yeni gün başlar.
    public static DateOnly TodayInTurkey(DateTime utcNow)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, Turkey));
    }

    // Takma adın başındaki ve sonundaki boşlukları siler. Geçersizse null döner.
    public static string? CleanNickname(string? nickname)
    {
        var trimmed = nickname?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxNicknameLength ? null : trimmed;
    }

    // Başlatma isteği geçerli mi?
    public static bool IsValid(string? mode, string? kind, string? region)
    {
        return mode switch
        {
            Daily => true,
            Typing => kind is not null && Kinds.Contains(kind)
                      && region is not null && Regions.ContainsKey(region),
            _ => false
        };
    }

    // Kaydedilmiş bir oyunun kuralları. Oyun başlarken doğrulandığı için burada geçerli kabul ediyoruz.
    public static RunRules For(GameRun run) => For(run.Mode, run.Region);

    public static RunRules For(string mode, string? region)
    {
        if (mode == Typing)
        {
            var r = Regions[region!];
            return new RunRules(r.TimeLimit, r.Countries, 0.5);
        }

        return new RunRules(1800, 10, 1.0);
    }
}
