using Microsoft.EntityFrameworkCore;
using Nereyiz.Api.Models;

namespace Nereyiz.Api.Data;

// Uygulama ile veritabanı arasındaki köprü.
// Buradaki her DbSet, veritabanında bir tabloya karşılık gelir.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<GameRun> GameRuns => Set<GameRun>();

    // Sınıflardan anlaşılamayan tablo ayarları burada yapılır.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // "Bu oyuncu son bir dakikada kaç oyun başlattı?" sorgusunu hızlandırır.
        modelBuilder.Entity<GameRun>()
            .HasIndex(r => new { r.PlayerId, r.StartedAt });

        // Bir oyuncu aynı günün günlük oyununu yalnızca bir kez başlatabilir.
        // Kuralı veritabanı da bildiği için aynı anda gelen iki istekten biri mutlaka reddedilir.
        // (Day boş olan typing oyunları bu kurala takılmaz: PostgreSQL boş değerleri birbirine eşit saymaz.)
        modelBuilder.Entity<GameRun>()
            .HasIndex(r => new { r.PlayerId, r.Day })
            .IsUnique();

        // Takma ad veritabanında da en fazla 20 karakter olabilir.
        modelBuilder.Entity<GameRun>()
            .Property(r => r.Nickname)
            .HasMaxLength(GameRules.MaxNicknameLength);
    }
}
