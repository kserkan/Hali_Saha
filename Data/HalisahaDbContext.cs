namespace HalisahaApi.Data;

using Microsoft.EntityFrameworkCore;

class HalisahaDbContext : DbContext
{
    public HalisahaDbContext(DbContextOptions<HalisahaDbContext> options) : base(options) { }

    public DbSet<MatchSettings> MatchSettings { get; set; }
    public DbSet<Player> Players { get; set; }
    public DbSet<MatchEvent> Events { get; set; }
    public DbSet<MatchHistory> MatchHistories { get; set; }
}
