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
