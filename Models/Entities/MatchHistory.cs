namespace HalisahaApi.Models.Entities;

using System.ComponentModel.DataAnnotations.Schema;

[Table("MatchHistory")]
class MatchHistory
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string TeamAName { get; set; } = string.Empty;
    public string TeamBName { get; set; } = string.Empty;
    public string? RefereeName { get; set; }
    public int ScoreA { get; set; }
    public int ScoreB { get; set; }
    public string? CreatedBy { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
}
