namespace HalisahaApi.Models.Entities;

using System.ComponentModel.DataAnnotations.Schema;

[Table("MatchEvents")]
class MatchEvent
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? PlayerId { get; set; }
    public string? PlayerName { get; set; }
    public string? Team { get; set; }
    public DateTime CreatedAt { get; set; }
}
