using Microsoft.AspNetCore.Mvc;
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
    public async Task<IActionResult> Start()
    {
        var run = new GameRun
        {
            Id = Guid.NewGuid(),
            StartedAt = DateTime.UtcNow // Saati oyuncu değil, sunucu yazar.
        };

        _db.GameRuns.Add(run);
        await _db.SaveChangesAsync();

        // 201 Created: "yeni bir kayıt oluşturdum, adresi de şu."
        return CreatedAtAction(nameof(GetById), new { id = run.Id }, run);
    }

    // Şimdilik günlük modun kuralları. Oyun modlarını ekleyince moda göre değişecek.
    private const int TotalQuestions = 10;          // En yüksek skor
    private const int TimeLimitSeconds = 1800;      // 30 dakika
    private const int GraceSeconds = 60;            // Ağ gecikmesi için ek süre
    private const double MinSecondsPerAnswer = 1.0; // Doğru cevap başına en az 1 saniye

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

        var now = DateTime.UtcNow;
        var usedSeconds = (now - run.StartedAt).TotalSeconds; // Süreyi sunucu hesaplar.

        if (usedSeconds > TimeLimitSeconds + GraceSeconds)
        {
            return BadRequest(new { error = "run_expired" });
        }

        if (request.Score < 0 || request.Score > TotalQuestions)
        {
            return BadRequest(new { error = "bad_score" });
        }

        // Örnek: 10 doğru cevap 4 saniyede verilemez.
        if (usedSeconds < request.Score * MinSecondsPerAnswer)
        {
            return BadRequest(new { error = "too_fast" });
        }

        run.FinishedAt = now;
        run.Score = request.Score;
        await _db.SaveChangesAsync(); // EF Core değişen alanlar için UPDATE çalıştırır.

        return Ok(new { run.Id, run.Score, usedSeconds = (int)Math.Ceiling(usedSeconds) });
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
