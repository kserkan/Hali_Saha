namespace HalisahaApi.Endpoints;

using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/login", async (LoginRequest request, HttpContext context, AuthService authService) =>
        {
            var result = await authService.LoginAsync(request, context);
            return result is null ? Results.Unauthorized() : Results.Ok(result);
        }).RequireRateLimiting("auth");

        group.MapPost("/register", async (RegisterRequest request, AuthService authService) =>
        {
            var result = await authService.RegisterAsync(request);
            if (result is null)
            {
                return Results.BadRequest(new { message = "Kayit islemi basarisiz." });
            }

            return Results.Ok(result);
        }).RequireRateLimiting("auth");

        group.MapGet("/check", () => Results.Ok(new { message = "Gecerli token." }));

        group.MapGet("/me", (HttpContext context) =>
        {
            var authContext = AuthService.GetAuthContext(context);
            if (authContext is null)
            {
                return Results.Unauthorized();
            }

            return Results.Ok(new
            {
                username = authContext.Username,
                role = authContext.Role
            });
        });

        group.MapGet("/users", async (HttpContext context, HalisahaDbContext db) =>
        {
            var authContext = AuthService.GetAuthContext(context);
            if (authContext is null)
            {
                return Results.Unauthorized();
            }

            if (!string.Equals(authContext.Role, "admin", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Forbid();
            }

            var users = await db.Users
                .OrderBy(u => u.CreatedAt)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Role,
                    u.CreatedAt
                })
                .ToListAsync();

            return Results.Ok(users);
        });

        group.MapPost("/refresh", async (HttpContext context, AuthService authService) =>
        {
            var result = await authService.RefreshAsync(context);
            return result is null ? Results.Unauthorized() : Results.Ok(result);
        });

        group.MapPost("/logout", async (HttpContext context, AuthService authService) =>
        {
            await authService.LogoutAsync(context);
            return Results.Ok(new { message = "Cikis yapildi." });
        });

        return app;
    }
}
