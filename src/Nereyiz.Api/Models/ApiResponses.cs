namespace Nereyiz.Api.Models;

// API'nin döndürdüğü cevaplar. Adı olan tipler sayesinde OpenAPI belgesi (Swagger)
// her cevabın hangi alanlardan oluştuğunu gösterebiliyor.

// Hatalı isteklerde dönen gövde. Örnek: { "error": "too_fast" }
public record ErrorResponse(string Error);

// GET /health
public record HealthResponse(string Status, DateTime Time);

// POST /runs/{id}/finish
public record FinishRunResponse(Guid Id, int Score, int UsedSeconds, bool Published);

// POST /runs/{id}/publish
public record PublishRunResponse(Guid Id, string Nickname, bool Published);

// Sıralamadaki bir satır, sıra numarasıyla.
public record RankedEntry(int Rank, string Nickname, int Score, int UsedSeconds, DateTime PublishedAt);

// GET /leaderboards/typing
public record TypingLeaderboardResponse(string Kind, string Region, int Total, IEnumerable<RankedEntry> Entries);

// GET /leaderboards/daily
public record DailyLeaderboardResponse(DateOnly Day, int Total, IEnumerable<RankedEntry> Entries);
