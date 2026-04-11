namespace HalisahaApi.Models.Dtos;

class MatchDto
{
    public string NameA { get; set; } = string.Empty;
    public string NameB { get; set; } = string.Empty;
    public string RefereeName { get; set; } = string.Empty;
    public int MatchDurationSeconds { get; set; }
    public List<PlayerDto> TeamA { get; set; } = new();
    public List<PlayerDto> TeamB { get; set; } = new();
    public Dictionary<string, string> Images { get; set; } = new();
}
