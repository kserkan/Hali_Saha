namespace HalisahaApi.Models.Entities;

using System.ComponentModel.DataAnnotations.Schema;

[Table("AuthSessions")]
class AuthSession
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
