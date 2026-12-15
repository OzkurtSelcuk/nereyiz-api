using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nereyiz.Api.Data;
using Nereyiz.Api.Models;

namespace Nereyiz.Api.Controllers;

[ApiController]
[Route("runs")]
public class RunsController : ControllerBase
{
    private readonly AppDbContext _db;

    // ASP.NET, AppDbContext'i Program.cs'teki AddDbContext sayesinde buraya kendisi verir.
    public RunsController(AppDbContext db)
    {
        _db = db;
    }

    // POST /runs: yeni bir oyun başlatır.
    [HttpPost]
    public async Task<IActionResult> Start(StartRunRequest request)
    {
        if (!GameRules.IsValid(request.Mode, request.Kind, request.Region))
        {
            return BadRequest(new { error = request.Mode is GameRules.Daily or GameRules.Typing ? "bad_quiz" : "bad_mode" });
        }

        var isTyping = request.Mode == GameRules.Typing;

        var run = new GameRun
        {
            Id = Guid.NewGuid(),
            Mode = request.Mode,
            Kind = isTyping ? request.Kind : null,     // Günlük modda tür ve bölge yok.
            Region = isTyping ? request.Region : null,
            StartedAt = DateTime.UtcNow // Saati oyuncu değil, sunucu yazar.
        };

        _db.GameRuns.Add(run);
        await _db.SaveChangesAsync();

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
        var now = DateTime.UtcNow;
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

        // "Henüz bitmemişse bitir" koşulunu veritabanının kendisine soruyoruz.
        // Aynı anda iki istek gelse bile veritabanı satırı yalnızca birine güncelletir:
        //   UPDATE "GameRuns" SET ... WHERE "Id" = @id AND "FinishedAt" IS NULL
        var updated = await _db.GameRuns
            .Where(r => r.Id == id && r.FinishedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.FinishedAt, now)
                .SetProperty(r => r.Score, request.Score));

        // Hiç satır güncellenmediyse başka bir istek bizden önce bitirmiş demektir.
        if (updated == 0)
        {
            return Conflict(new { error = "run_finished" });
        }

        return Ok(new { run.Id, request.Score, usedSeconds = (int)Math.Ceiling(usedSeconds) });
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
