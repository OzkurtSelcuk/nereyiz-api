using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Nereyiz.Api.Data;
using Nereyiz.Api.Models;

namespace Nereyiz.Api.Controllers;

[ApiController]
[Route("runs")]
public class RunsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _time;

    // ASP.NET, AppDbContext'i ve saati Program.cs'teki kayıtlar sayesinde buraya kendisi verir.
    public RunsController(AppDbContext db, TimeProvider time)
    {
        _db = db;
        _time = time;
    }

    // POST /runs: yeni bir oyun başlatır.
    [HttpPost]
    public async Task<IActionResult> Start(StartRunRequest request)
    {
        // playerId gönderilmezse Guid'in boş değeri (00000000-...) gelir.
        if (request.PlayerId == Guid.Empty)
        {
            return BadRequest(new { error = "player_required" });
        }

        if (!GameRules.IsValid(request.Mode, request.Kind, request.Region))
        {
            return BadRequest(new { error = request.Mode is GameRules.Daily or GameRules.Typing ? "bad_quiz" : "bad_mode" });
        }

        var now = _time.GetUtcNow().UtcDateTime;

        // Aynı oyuncu bir dakikada en fazla 15 oyun başlatabilir.
        var recentRuns = await _db.GameRuns
            .CountAsync(r => r.PlayerId == request.PlayerId && r.StartedAt > now.AddMinutes(-1));

        if (recentRuns >= GameRules.MaxRunsPerMinute)
        {
            // 429 Too Many Requests: "çok sık istek gönderiyorsun, biraz bekle."
            return StatusCode(StatusCodes.Status429TooManyRequests, new { error = "too_many_runs" });
        }

        var isTyping = request.Mode == GameRules.Typing;

        var run = new GameRun
        {
            Id = Guid.NewGuid(),
            PlayerId = request.PlayerId,
            Mode = request.Mode,
            Kind = isTyping ? request.Kind : null,     // Günlük modda tür ve bölge yok.
            Region = isTyping ? request.Region : null,
            Day = isTyping ? null : GameRules.TodayInTurkey(now),
            StartedAt = now // Saati oyuncu değil, sunucu yazar.
        };

        _db.GameRuns.Add(run);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Veritabanındaki benzersizlik kuralı (PlayerId + Day) ihlal edildi:
            // bu oyuncu bugünün günlük oyununu zaten başlatmış.
            return Conflict(new { error = "daily_played" });
        }

        // 201 Created: "yeni bir kayıt oluşturdum, adresi de şu."
        return CreatedAtAction(nameof(GetById), new { id = run.Id }, run);
    }

    private const int GraceSeconds = 60; // Ağ gecikmesi için süre sınırına eklenen pay

    // POST /runs/{id}/finish: oyunu bitirir ve skoru kaydeder.
    [HttpPost("{id:guid}/finish")]
    public async Task<IActionResult> Finish(Guid id, FinishRunRequest request)
    {
        var run = await _db.GameRuns.FindAsync(id);

        if (run is null)
        {
            return NotFound(new { error = "run_not_found" });
        }

        // 409 Conflict: "bu istek kaydın şu anki durumuyla çelişiyor."
        if (run.FinishedAt is not null)
        {
            return Conflict(new { error = "run_finished" });
        }

        var rules = GameRules.For(run); // Süre sınırı ve en yüksek skor oyunun moduna göre değişir.
        var now = _time.GetUtcNow().UtcDateTime;
        var usedSeconds = (now - run.StartedAt).TotalSeconds; // Süreyi sunucu hesaplar.

        if (usedSeconds > rules.TimeLimitSeconds + GraceSeconds)
        {
            return BadRequest(new { error = "run_expired" });
        }

        if (request.Score < 0 || request.Score > rules.TotalQuestions)
        {
            return BadRequest(new { error = "bad_score" });
        }

        // Örnek: 10 doğru cevap 4 saniyede verilemez.
        if (usedSeconds < request.Score * rules.MinSecondsPerAnswer)
        {
            return BadRequest(new { error = "too_fast" });
        }

        // Takma ad gönderildiyse geçerli olmalı.
        string? nickname = null;
        if (request.Nickname is not null)
        {
            nickname = GameRules.CleanNickname(request.Nickname);
            if (nickname is null)
            {
                return BadRequest(new { error = "bad_nickname" });
            }
        }

        // 0 puanlık oyunlar sıralamaya girmez.
        var publish = nickname is not null && request.Score > 0;
        var savedSeconds = Math.Min((int)Math.Ceiling(usedSeconds), rules.TimeLimitSeconds);

        // "Henüz bitmemişse bitir" koşulunu veritabanının kendisine soruyoruz.
        // Aynı anda iki istek gelse bile veritabanı satırı yalnızca birine güncelletir:
        //   UPDATE "GameRuns" SET ... WHERE "Id" = @id AND "FinishedAt" IS NULL
        var updated = await _db.GameRuns
            .Where(r => r.Id == id && r.FinishedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.FinishedAt, now)
                .SetProperty(r => r.Score, request.Score)
                .SetProperty(r => r.UsedSeconds, savedSeconds)
                .SetProperty(r => r.Nickname, publish ? nickname : null)
                .SetProperty(r => r.PublishedAt, publish ? now : (DateTime?)null));

        // Hiç satır güncellenmediyse başka bir istek bizden önce bitirmiş demektir.
        if (updated == 0)
        {
            return Conflict(new { error = "run_finished" });
        }

        return Ok(new { run.Id, request.Score, usedSeconds = savedSeconds, published = publish });
    }

    // POST /runs/{id}/publish: bitmiş ama yayınlanmamış bir skoru takma adla sıralamaya ekler.
    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, PublishRunRequest request)
    {
        var run = await _db.GameRuns.FindAsync(id);

        if (run is null)
        {
            return NotFound(new { error = "run_not_found" });
        }

        if (run.FinishedAt is null)
        {
            return Conflict(new { error = "run_not_finished" });
        }

        var now = _time.GetUtcNow().UtcDateTime;

        if (now - run.FinishedAt > GameRules.PublishWindow)
        {
            return BadRequest(new { error = "run_expired" });
        }

        if (run.Score is null or <= 0)
        {
            return BadRequest(new { error = "bad_score" });
        }

        var nickname = GameRules.CleanNickname(request.Nickname);
        if (nickname is null)
        {
            return BadRequest(new { error = "bad_nickname" });
        }

        // Bitirmedeki gibi: aynı skor aynı anda iki kez yayınlanamaz.
        var updated = await _db.GameRuns
            .Where(r => r.Id == id && r.PublishedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Nickname, nickname)
                .SetProperty(r => r.PublishedAt, now));

        if (updated == 0)
        {
            return Conflict(new { error = "already_published" });
        }

        return Ok(new { run.Id, nickname, published = true });
    }

    // GET /runs/{id}: tek bir oyunu getirir.
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var run = await _db.GameRuns.FindAsync(id);

        if (run is null)
        {
            return NotFound();
        }

        return Ok(run);
    }
}
