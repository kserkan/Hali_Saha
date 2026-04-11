namespace HalisahaApi.Models.Entities;

using System.ComponentModel.DataAnnotations.Schema;

[Table("AuthAuditLogs")]
class AuthAuditLog
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}
