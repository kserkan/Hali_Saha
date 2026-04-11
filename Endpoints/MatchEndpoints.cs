namespace HalisahaApi.Endpoints;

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

        group.MapPost("/match", async (MatchDto dto, MatchService matchService) =>
        {
            await matchService.SaveMatchAsync(dto, "admin");
            return Results.Ok(new { message = "Maç veritabanına başarıyla kaydedildi!" });
        });

        group.MapDelete("/match", async (MatchService matchService) =>
        {
            await matchService.ClearMatchAsync();
            return Results.Ok(new { message = "Tüm veriler silindi." });
        });

        return app;
    }
}
