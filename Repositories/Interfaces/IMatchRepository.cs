namespace HalisahaApi.Repositories.Interfaces;

interface IMatchRepository
{
    Task<MatchSettings?> GetCurrentSettingsAsync();
    Task<List<Player>> GetPlayersAsync();
    Task<List<MatchEvent>> GetRecentEventsAsync(int take = 50);
    Task<List<MatchHistory>> GetHistoryAsync(string? query, DateTime? from, DateTime? to, int take = 100);
    Task ClearMatchAsync();
    Task SaveMatchAsync(MatchSettings settings, IEnumerable<Player> players, MatchHistory history);
    Task AddEventAsync(MatchEvent matchEvent);
    Task SaveChangesAsync();
}
