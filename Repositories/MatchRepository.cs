using Microsoft.EntityFrameworkCore;
using HalisahaApi.Repositories.Interfaces;

namespace HalisahaApi.Repositories;

class MatchRepository : IMatchRepository
{
    private readonly HalisahaDbContext db;

    public MatchRepository(HalisahaDbContext db)
    {
        this.db = db;
    }

    public Task<MatchSettings?> GetCurrentSettingsAsync() => db.MatchSettings.FirstOrDefaultAsync();

    public Task<List<Player>> GetPlayersAsync() => db.Players.ToListAsync();

    public Task<List<MatchEvent>> GetRecentEventsAsync(int take = 50) =>
        db.Events.OrderByDescending(e => e.CreatedAt).Take(take).ToListAsync();

    public Task<List<MatchHistory>> GetHistoryAsync(string? query, DateTime? from, DateTime? to, int take = 100)
    {
        var historyQuery = db.MatchHistories.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var search = query.Trim();
            historyQuery = historyQuery.Where(h =>
                h.TeamAName.Contains(search) ||
                h.TeamBName.Contains(search) ||
                (h.RefereeName != null && h.RefereeName.Contains(search)) ||
                (h.CreatedBy != null && h.CreatedBy.Contains(search)));
        }

        if (from.HasValue)
        {
            historyQuery = historyQuery.Where(h => h.CreatedAt >= from.Value.ToUniversalTime());
        }

        if (to.HasValue)
        {
            historyQuery = historyQuery.Where(h => h.CreatedAt <= to.Value.ToUniversalTime());
        }

        return historyQuery.OrderByDescending(h => h.CreatedAt).Take(take).ToListAsync();
    }

    public async Task ClearMatchAsync()
    {
        db.Players.RemoveRange(db.Players);
        db.MatchSettings.RemoveRange(db.MatchSettings);
        db.Events.RemoveRange(db.Events);
        await db.SaveChangesAsync();
    }

    public async Task SaveMatchAsync(MatchSettings settings, IEnumerable<Player> players, MatchHistory history)
    {
        db.Players.RemoveRange(db.Players);
        db.MatchSettings.RemoveRange(db.MatchSettings);
        await db.SaveChangesAsync();

        db.MatchSettings.Add(settings);
        foreach (var player in players)
        {
            db.Players.Add(player);
        }

        db.MatchHistories.Add(history);
        await db.SaveChangesAsync();
    }

    public Task AddEventAsync(MatchEvent matchEvent)
    {
        db.Events.Add(matchEvent);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
