using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations.Schema;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.RateLimiting;
 
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=halisaha.db";
var authWindowSeconds = int.TryParse(builder.Configuration["Auth:RateLimitWindowSeconds"], out var parsedWindow)
    ? parsedWindow
    : 60;
var authPermitLimit = int.TryParse(builder.Configuration["Auth:RateLimitPermitLimit"], out var parsedPermit)
    ? parsedPermit
    : 8;
var authEnabled = bool.TryParse(builder.Configuration["Auth:Enabled"], out var parsedAuthEnabled)
    ? parsedAuthEnabled
    : false;

// CORS Ayarı (Frontend'in erişebilmesi için)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

// SQLite Veritabanını Sisteme Tanıt
builder.Services.AddDbContext<HalisahaDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IMatchRepository, MatchRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MatchService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("auth", policy =>
    {
        policy.Window = TimeSpan.FromSeconds(authWindowSeconds);
        policy.PermitLimit = authPermitLimit;
        policy.QueueLimit = 0;
        policy.AutoReplenishment = true;
    });
});

var app = builder.Build();
app.UseCors("AllowAll");
app.UseRateLimiter();
app.UseSwagger();
app.UseSwaggerUI();

app.Use(async (context, next) =>
{
    if (!authEnabled)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Items["auth"] = new AuthContext("admin", "admin");
        }

        await next();
        return;
    }

    if (context.Request.Path.StartsWithSegments("/api") &&
        !context.Request.Path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase) &&
        !context.Request.Path.Equals("/api/auth/register", StringComparison.OrdinalIgnoreCase))
    {
        using var scope = app.Services.CreateScope();
        var authService = scope.ServiceProvider.GetRequiredService<AuthService>();
        if (!await authService.TryAuthorizeAsync(context))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { message = "Giris gerekli." });
            return;
        }
    }

    await next();
});

// Uygulama başlarken veritabanı dosyasını (halisaha.db) ve tabloları otomatik oluştur
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HalisahaDbContext>();
    db.Database.EnsureCreated();
    DatabaseInitializer.EnsureDatabaseSchema(db);
}

app.MapSystemEndpoints();
app.MapAuthEndpoints();
app.MapMatchEndpoints();

app.Run();
