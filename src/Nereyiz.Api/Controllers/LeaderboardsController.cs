using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nereyiz.Api.Data;
using Nereyiz.Api.Models;

namespace Nereyiz.Api.Controllers;

// Sıralama: yüksek skor önce gelir; skor eşitse daha kısa sürede bitiren,
// o da eşitse skorunu daha önce yayınlayan öne geçer.
[ApiController]
[Route("leaderboards")]
[Tags("Sıralamalar")]
[Produces("application/json")]
public class LeaderboardsController : ControllerBase
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 100;

    private readonly AppDbContext _db;
    private readonly TimeProvider _time;

    public LeaderboardsController(AppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    // GET /leaderboards/typing?kind=flags&region=europe
    // Her oyuncunun o bölgedeki yalnızca en iyi skoru listelenir.
    [HttpGet("typing")]
    [EndpointSummary("Yazma oyunlarının sıralaması")]
    [EndpointDescription("""
        Bir tür ve bölge için her oyuncunun yalnızca en iyi skorunu listeler. Sıralama: yüksek skor, eşitse kısa süre,
        o da eşitse önce yayınlanan. Örnek: `kind=flags`, `region=europe`. `limit` 1 ile 100 arasındadır (varsayılan 50).
        """)]
    [ProducesResponseType<TypingLeaderboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Typing(string kind, string region, int limit = DefaultLimit)
    {
        if (!GameRules.IsValid(GameRules.Typing, kind, region))
        {
            return BadRequest(new ErrorResponse("bad_quiz"));
        }

        limit = Math.Clamp(limit, 1, MaxLimit);

        // "Her oyuncunun en iyi skoru"nu PostgreSQL'in DISTINCT ON özelliği tek sorguda verir.
        // {kind}, {region} ve {limit} metnin içine yapıştırılmaz, ayrı parametre olarak gönderilir.
        // Bu sayede biri kind olarak SQL kodu gönderse bile çalıştırılamaz (SQL injection).
        var entries = await _db.Database.SqlQuery<LeaderboardEntry>($"""
            SELECT "Nickname", "Score", "UsedSeconds", "PublishedAt"
            FROM (
                SELECT DISTINCT ON ("PlayerId") "Nickname", "Score", "UsedSeconds", "PublishedAt"
                FROM "GameRuns"
                WHERE "PublishedAt" IS NOT NULL
                  AND "Mode" = 'typing' AND "Kind" = {kind} AND "Region" = {region}
                ORDER BY "PlayerId", "Score" DESC, "UsedSeconds", "PublishedAt"
            ) AS best
            ORDER BY "Score" DESC, "UsedSeconds", "PublishedAt"
            LIMIT {limit}
            """).ToListAsync();

        var total = GameRules.For(GameRules.Typing, region).TotalQuestions;
        return Ok(new TypingLeaderboardResponse(kind, region, total, WithRank(entries)));
    }

    // GET /leaderboards/daily?day=2026-12-15  (day verilmezse bugün)
    // Günlük oyun zaten oyuncu başına bir kez oynanabildiği için burada LINQ yeterli.
    [HttpGet("daily")]
    [EndpointSummary("Günlük oyunun sıralaması")]
    [EndpointDescription("`day` verilmezse Türkiye saatine göre bugünün sıralaması gelir. Örnek: `day=2026-12-15`.")]
    [ProducesResponseType<DailyLeaderboardResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Daily(DateOnly? day, int limit = DefaultLimit)
    {
        var selectedDay = day ?? GameRules.TodayInTurkey(_time.GetUtcNow().UtcDateTime);
        limit = Math.Clamp(limit, 1, MaxLimit);

        var entries = await _db.GameRuns
            .Where(r => r.Mode == GameRules.Daily && r.Day == selectedDay && r.PublishedAt != null)
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.UsedSeconds)
            .ThenBy(r => r.PublishedAt)
            .Take(limit)
            .Select(r => new LeaderboardEntry(r.Nickname!, r.Score!.Value, r.UsedSeconds!.Value, r.PublishedAt!.Value))
            .ToListAsync();

        return Ok(new DailyLeaderboardResponse(selectedDay, GameRules.For(GameRules.Daily, null).TotalQuestions, WithRank(entries)));
    }

    // Listeye sıra numarası ekler: 1, 2, 3...
    private static IEnumerable<RankedEntry> WithRank(List<LeaderboardEntry> entries)
    {
        return entries.Select((e, i) => new RankedEntry(i + 1, e.Nickname, e.Score, e.UsedSeconds, e.PublishedAt));
    }
}
