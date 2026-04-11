namespace HalisahaApi.Endpoints;

using Microsoft.EntityFrameworkCore;

static class MatchEndpoints
{
    public static IEndpointRouteBuilder MapMatchEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api");

        group.MapGet("/match", async (MatchService matchService) =>
        {
            var dto = await matchService.GetCurrentMatchAsync();
            return dto is null ? Results.NotFound(new { message = "Henüz kaydedilmiş bir maç yok." }) : Results.Ok(dto);
        });

        group.MapGet("/events", async (MatchService matchService) =>
        {
            var events = await matchService.GetRecentEventsAsync();

            return Results.Ok(events);
        });

        group.MapGet("/matches/history", async (string? q, DateTime? from, DateTime? to, MatchService matchService) =>
        {
            var history = await matchService.GetHistoryAsync(q, from, to);

            return Results.Ok(history);
        });

        group.MapPost("/events", async (EventDto dto, MatchService matchService) =>
        {
            await matchService.AddEventAsync(dto);

            return Results.Ok(new { message = "Olay kaydedildi." });
        });

        group.MapPost("/match", async (MatchDto dto, HttpContext context, MatchService matchService) =>
        {
            var authContext = AuthService.GetAuthContext(context);
            if (authContext is null)
            {
                return Results.Unauthorized();
            }

            if (!await matchService.HasMatchOwnerAccessAsync(authContext))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            await matchService.SaveMatchAsync(dto, authContext.Username);
            return Results.Ok(new { message = "Maç veritabanına başarıyla kaydedildi!" });
        });

        group.MapDelete("/match", async (HttpContext context, MatchService matchService) =>
        {
            var authContext = AuthService.GetAuthContext(context);
            if (authContext is null)
            {
                return Results.Unauthorized();
            }

            if (!await matchService.HasMatchOwnerAccessAsync(authContext))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            await matchService.ClearMatchAsync();
            return Results.Ok(new { message = "Tüm veriler silindi." });
        });

        return app;
    }
}
