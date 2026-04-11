namespace HalisahaApi.Repositories.Interfaces;

interface IAuthRepository
{
    Task<AuthUser?> GetUserByNormalizedUsernameAsync(string normalizedUsername);
    Task<bool> UserExistsAsync(string normalizedUsername);
    Task AddUserAsync(AuthUser user);
    Task<AuthSession?> GetActiveSessionByTokenHashAsync(string tokenHash);
    Task RevokeSessionAsync(AuthSession session);
    Task AddSessionAsync(AuthSession session);
    Task AddAuditLogAsync(AuthAuditLog log);
    Task<List<AuthUser>> GetUsersAsync();
    Task SaveChangesAsync();
}
