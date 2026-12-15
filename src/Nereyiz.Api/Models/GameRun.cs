namespace Nereyiz.Api.Models;

// Bir oyun oturumu. Veritabanında her oyun bir satır olacak.
public class GameRun
{
    public Guid Id { get; set; }

    // Oyun başladığı anda sunucu tarafından yazılır (UTC).
    public DateTime StartedAt { get; set; }

    // Oyun bitene kadar boştur (null).
    public DateTime? FinishedAt { get; set; }

    // Oyun bitene kadar boştur (null).
    public int? Score { get; set; }
}
