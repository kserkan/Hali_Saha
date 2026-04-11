namespace HalisahaApi.Models.Entities;

class MatchSettings
{
    public int Id { get; set; }
    public string TeamAName { get; set; } = string.Empty;
    public string TeamBName { get; set; } = string.Empty;
    public string RefereeName { get; set; } = string.Empty;
    public int MatchDurationSeconds { get; set; }
    public string? OwnerUsername { get; set; }
}
