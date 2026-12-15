namespace Nereyiz.Api.Models;

// Sıralamadaki bir satır. Oyuncunun kimliği (PlayerId) dışarıya verilmez.
public record LeaderboardEntry(string Nickname, int Score, int UsedSeconds, DateTime PublishedAt);
