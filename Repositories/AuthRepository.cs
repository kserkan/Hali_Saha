using Microsoft.EntityFrameworkCore;
using HalisahaApi.Repositories.Interfaces;

namespace HalisahaApi.Repositories;

class AuthRepository : IAuthRepository
{
    private readonly HalisahaDbContext db;

    public AuthRepository(HalisahaDbContext db)
    {
        this.db = db;
    }

    public Task<AuthUser?> GetUserByNormalizedUsernameAsync(string normalizedUsername) =>
        db.Users.FirstOrDefaultAsync(u => u.NormalizedUsername == normalizedUsername);

    public Task<bool> UserExistsAsync(string normalizedUsername) =>
        db.Users.AnyAsync(u => u.NormalizedUsername == normalizedUsername);

    public Task AddUserAsync(AuthUser user)
    {
        db.Users.Add(user);
        return Task.CompletedTask;
    }

    public Task<AuthSession?> GetActiveSessionByTokenHashAsync(string tokenHash) =>
        db.Sessions.FirstOrDefaultAsync(s => s.TokenHash == tokenHash && s.RevokedAt == null);

    public Task RevokeSessionAsync(AuthSession session)
    {
        session.RevokedAt = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task AddSessionAsync(AuthSession session)
    {
        db.Sessions.Add(session);
        return Task.CompletedTask;
    }

    public Task AddAuditLogAsync(AuthAuditLog log)
    {
        db.AuthAuditLogs.Add(log);
        return Task.CompletedTask;
    }

    public Task<List<AuthUser>> GetUsersAsync() =>
        db.Users.OrderBy(u => u.CreatedAt).ToListAsync();

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
