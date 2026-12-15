namespace Nereyiz.Api.Models;

// Bir oyun oturumu. Veritabanında her oyun bir satır olacak.
public class GameRun
{
    public Guid Id { get; set; }

    // "daily" ya da "typing"
    public string Mode { get; set; } = GameRules.Daily;

    // Yalnızca typing modunda dolu: "countries", "capitals" ya da "flags"
    public string? Kind { get; set; }

    // Yalnızca typing modunda dolu: "world", "europe" ...
    public string? Region { get; set; }

    // Oyun başladığı anda sunucu tarafından yazılır (UTC).
    public DateTime StartedAt { get; set; }

    // Oyun bitene kadar boştur (null).
    public DateTime? FinishedAt { get; set; }

    // Oyun bitene kadar boştur (null).
    public int? Score { get; set; }
}
