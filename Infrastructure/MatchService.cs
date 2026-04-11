namespace HalisahaApi.Infrastructure;

using System.Text.Json;
using HalisahaApi.Repositories.Interfaces;

class MatchService
{
    private readonly IMatchRepository matchRepository;

    public MatchService(IMatchRepository matchRepository)
    {
        this.matchRepository = matchRepository;
    }

    public async Task<MatchDto?> GetCurrentMatchAsync()
    {
        var settings = await matchRepository.GetCurrentSettingsAsync();
        if (settings is null)
        {
            return null;
        }

        var allPlayers = await matchRepository.GetPlayersAsync();
        return new MatchDto
        {
            NameA = settings.TeamAName,
            NameB = settings.TeamBName,
            RefereeName = settings.RefereeName,
            MatchDurationSeconds = settings.MatchDurationSeconds,
            TeamA = allPlayers.Where(p => p.Team == "A").Select(p => new PlayerDto
            {
                Id = p.Id,
                Name = p.Name,
                Goals = p.Goals,
                Assists = p.Assists,
                YellowCards = p.YellowCards,
                RedCards = p.RedCards
            }).ToList(),
            TeamB = allPlayers.Where(p => p.Team == "B").Select(p => new PlayerDto
            {
                Id = p.Id,
                Name = p.Name,
                Goals = p.Goals,
                Assists = p.Assists,
                YellowCards = p.YellowCards,
                RedCards = p.RedCards
            }).ToList(),
            Images = allPlayers.Where(p => !string.IsNullOrEmpty(p.ImageData)).ToDictionary(p => p.Id, p => p.ImageData!)
        };
    }

    public async Task SaveMatchAsync(MatchDto dto, string ownerUsername)
    {
        var settings = new MatchSettings
        {
            Id = 1,
            TeamAName = dto.NameA,
            TeamBName = dto.NameB,
            RefereeName = dto.RefereeName,
            MatchDurationSeconds = dto.MatchDurationSeconds,
            OwnerUsername = ownerUsername
        };

        var players = new List<Player>();

        foreach (var p in dto.TeamA)
        {
            players.Add(new Player
            {
                Id = p.Id,
                Name = p.Name,
                Team = "A",
                ImageData = dto.Images != null && dto.Images.ContainsKey(p.Id) ? dto.Images[p.Id] : null,
                Goals = p.Goals,
                Assists = p.Assists,
                YellowCards = p.YellowCards,
                RedCards = p.RedCards
            });
        }

        foreach (var p in dto.TeamB)
        {
            players.Add(new Player
            {
                Id = p.Id,
                Name = p.Name,
                Team = "B",
                ImageData = dto.Images != null && dto.Images.ContainsKey(p.Id) ? dto.Images[p.Id] : null,
                Goals = p.Goals,
                Assists = p.Assists,
                YellowCards = p.YellowCards,
                RedCards = p.RedCards
            });
        }

        var scoreA = dto.TeamA.Sum(p => p.Goals);
        var scoreB = dto.TeamB.Sum(p => p.Goals);
        var history = new MatchHistory
        {
            CreatedAt = DateTime.UtcNow,
            TeamAName = dto.NameA,
            TeamBName = dto.NameB,
            RefereeName = dto.RefereeName,
            ScoreA = scoreA,
            ScoreB = scoreB,
            CreatedBy = ownerUsername,
            PayloadJson = JsonSerializer.Serialize(dto)
        };

        await matchRepository.SaveMatchAsync(settings, players, history);
    }

    public async Task ClearMatchAsync()
    {
        await matchRepository.ClearMatchAsync();
    }

    public async Task<bool> HasMatchOwnerAccessAsync(AuthContext authContext)
    {
        var settings = await matchRepository.GetCurrentSettingsAsync();
        if (settings is null || string.IsNullOrWhiteSpace(settings.OwnerUsername))
        {
            return true;
        }

        if (string.Equals(authContext.Role, "admin", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(settings.OwnerUsername, authContext.Username, StringComparison.OrdinalIgnoreCase);
    }

    public async Task<List<EventDto>> GetRecentEventsAsync()
    {
        var events = await matchRepository.GetRecentEventsAsync();
        return events.Select(e => new EventDto
        {
            Id = e.Id,
            Type = e.Type,
            Message = e.Message,
            PlayerId = e.PlayerId,
            PlayerName = e.PlayerName,
            Team = e.Team,
            CreatedAt = e.CreatedAt
        }).ToList();
    }

    public async Task<List<object>> GetHistoryAsync(string? query, DateTime? from, DateTime? to)
    {
        var history = await matchRepository.GetHistoryAsync(query, from, to);
        return history.Select(h => new
        {
            h.Id,
            h.CreatedAt,
            h.TeamAName,
            h.TeamBName,
            h.ScoreA,
            h.ScoreB,
            h.RefereeName,
            h.CreatedBy
        }).Cast<object>().ToList();
    }

    public async Task AddEventAsync(EventDto dto)
    {
        var eventRow = new MatchEvent
        {
            Type = dto.Type,
            Message = dto.Message,
            PlayerId = dto.PlayerId,
            PlayerName = dto.PlayerName,
            Team = dto.Team,
            CreatedAt = dto.CreatedAt == default ? DateTime.UtcNow : dto.CreatedAt.ToUniversalTime()
        };

        await matchRepository.AddEventAsync(eventRow);
        await matchRepository.SaveChangesAsync();
    }
}
