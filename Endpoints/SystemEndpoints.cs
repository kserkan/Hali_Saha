namespace HalisahaApi.Endpoints;

static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", (IWebHostEnvironment environment) =>
            Results.File(Path.Combine(environment.ContentRootPath, "halisaha.html"), "text/html"));

        app.MapGet("/api/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }));

        return app;
    }
}
