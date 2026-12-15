namespace Nereyiz.Api.Models;

// Bir oyunun kuralları: süre sınırı, en yüksek skor ve cevap başına en kısa süre.
public record RunRules(int TimeLimitSeconds, int TotalQuestions, double MinSecondsPerAnswer);

// Nereyiz'deki oyun modları ve kuralları. (Supabase'deki start_run / finish_run ile aynı.)
public static class GameRules
{
    public const string Daily = "daily";   // Günün 10 sorusu
    public const string Typing = "typing"; // Bir bölgedeki ülkeleri yazma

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
    public static RunRules For(GameRun run)
    {
        if (run.Mode == Typing)
        {
            var region = Regions[run.Region!];
            return new RunRules(region.TimeLimit, region.Countries, 0.5);
        }

        return new RunRules(1800, 10, 1.0);
    }
}
