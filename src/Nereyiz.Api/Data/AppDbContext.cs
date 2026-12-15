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
}
