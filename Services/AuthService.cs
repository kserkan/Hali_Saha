namespace HalisahaApi.Services;

using System.Security.Cryptography;
using HalisahaApi.Repositories.Interfaces;

class AuthService
{
    private readonly int authTokenLifetimeMinutes;
    private readonly string authUsername;
    private readonly string authPassword;
    private readonly IAuthRepository authRepository;

    public AuthService(IConfiguration configuration, IAuthRepository authRepository)
    {
        authTokenLifetimeMinutes = int.TryParse(configuration["Auth:TokenLifetimeMinutes"], out var parsedLifetime) ? parsedLifetime : 180;
        authUsername = configuration["Auth:Username"] ?? "admin";
        authPassword = configuration["Auth:Password"] ?? "1234";
        this.authRepository = authRepository;
    }

    public async Task<bool> TryAuthorizeAsync(HttpContext context)
    {
        var token = GetBearerToken(context);
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var tokenHash = HashToken(token);
        var session = await authRepository.GetActiveSessionByTokenHashAsync(tokenHash);
        if (session is null)
        {
            return false;
        }

        if (session.ExpiresAt <= DateTime.UtcNow)
        {
            await authRepository.RevokeSessionAsync(session);
            await authRepository.SaveChangesAsync();
            return false;
        }

        var role = string.Equals(session.Username, authUsername, StringComparison.OrdinalIgnoreCase)
            ? "admin"
            : await authRepository.GetUserByNormalizedUsernameAsync(session.Username.ToLowerInvariant()) is { } user
                ? user.Role
                : "user";

        context.Items["auth"] = new AuthContext(session.Username, role);
        return true;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, HttpContext context)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var user = await authRepository.GetUserByNormalizedUsernameAsync(normalizedUsername);
        if (user is not null && VerifyPassword(request.Password, user.PasswordHash))
        {
            if (IsLegacyHash(user.PasswordHash))
            {
                user.PasswordHash = HashPassword(request.Password);
                await authRepository.SaveChangesAsync();
            }

            var session = await CreateSessionAsync(user.Username);
            await WriteAuditLogAsync(user.Username, "login", true, context, null);

            return new LoginResponse
            {
                Token = session.Token,
                ExpiresAt = session.ExpiresAt,
                Username = user.Username
            };
        }

        if (request.Username == authUsername && request.Password == authPassword)
        {
            var session = await CreateSessionAsync(authUsername);
            await WriteAuditLogAsync(authUsername, "login", true, context, "config-user");

            return new LoginResponse
            {
                Token = session.Token,
                ExpiresAt = session.ExpiresAt,
                Username = authUsername
            };
        }

        await WriteAuditLogAsync(request.Username.Trim(), "login", false, context, "invalid-credentials");
        return null;
    }

    public async Task<LoginResponse?> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var username = request.Username.Trim();
        var normalizedUsername = username.ToLowerInvariant();

        if (username.Length < 3 || request.Password.Length < 4)
        {
            return null;
        }

        var exists = await authRepository.UserExistsAsync(normalizedUsername);
        if (exists)
        {
            return null;
        }

        var user = new AuthUser
        {
            Username = username,
            NormalizedUsername = normalizedUsername,
            PasswordHash = HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            Role = "user"
        };

        await authRepository.AddUserAsync(user);
        await authRepository.SaveChangesAsync();

        var session = await CreateSessionAsync(user.Username);
        await WriteAuditLogAsync(user.Username, "register", true, null, null);

        return new LoginResponse
        {
            Token = session.Token,
            ExpiresAt = session.ExpiresAt,
            Username = user.Username
        };
    }

    public async Task<LoginResponse?> RefreshAsync(HttpContext context)
    {
        var token = GetBearerToken(context);
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var tokenHash = HashToken(token);
        var existingSession = await authRepository.GetActiveSessionByTokenHashAsync(tokenHash);
        if (existingSession is null || existingSession.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        await authRepository.RevokeSessionAsync(existingSession);
        await authRepository.SaveChangesAsync();
        var newSession = await CreateSessionAsync(existingSession.Username);
        await WriteAuditLogAsync(existingSession.Username, "refresh", true, context, null);

        return new LoginResponse
        {
            Token = newSession.Token,
            ExpiresAt = newSession.ExpiresAt,
            Username = existingSession.Username
        };
    }

    public async Task LogoutAsync(HttpContext context)
    {
        var token = GetBearerToken(context);
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        var tokenHash = HashToken(token);
        var session = await authRepository.GetActiveSessionByTokenHashAsync(tokenHash);
        if (session is not null)
        {
            await authRepository.RevokeSessionAsync(session);
            await authRepository.SaveChangesAsync();
            await WriteAuditLogAsync(session.Username, "logout", true, context, null);
        }
    }

    public string GetCurrentAdminUsername() => authUsername;

    public static AuthContext? GetAuthContext(HttpContext? httpContext)
    {
        if (httpContext is null)
        {
            return null;
        }

        if (httpContext.Items.TryGetValue("auth", out var value) && value is AuthContext auth)
        {
            return auth;
        }

        return null;
    }

    private async Task<(string Token, DateTime ExpiresAt)> CreateSessionAsync(string username)
    {
        var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        var expiresAt = DateTime.UtcNow.AddMinutes(authTokenLifetimeMinutes);

        await authRepository.AddSessionAsync(new AuthSession
        {
            Username = username,
            TokenHash = HashToken(token),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt
        });
        await authRepository.SaveChangesAsync();

        return (token, expiresAt);
    }

    private static string? GetBearerToken(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return header[7..].Trim();
        }

        return null;
    }

    private static string HashPassword(string password)
    {
        const int iterations = 100_000;
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2${iterations}${Convert.ToHexString(salt)}${Convert.ToHexString(hash)}";
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
        {
            var parts = storedHash.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out var iterations))
            {
                return false;
            }

            var salt = Convert.FromHexString(parts[2]);
            var expectedHash = Convert.FromHexString(parts[3]);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        var bytes = System.Text.Encoding.UTF8.GetBytes(password);
        var legacyHash = Convert.ToHexString(SHA256.HashData(bytes));
        return string.Equals(legacyHash, storedHash, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLegacyHash(string storedHash) => !storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal);

    private static string HashToken(string token)
    {
        var tokenBytes = System.Text.Encoding.UTF8.GetBytes(token);
        return Convert.ToHexString(SHA256.HashData(tokenBytes));
    }

    private async Task WriteAuditLogAsync(string username, string action, bool success, HttpContext? context, string? details)
    {
        await authRepository.AddAuditLogAsync(new AuthAuditLog
        {
            Username = username,
            Action = action,
            Success = success,
            IpAddress = context?.Connection.RemoteIpAddress?.ToString(),
            Details = details,
            CreatedAt = DateTime.UtcNow
        });
        await authRepository.SaveChangesAsync();
    }
}
