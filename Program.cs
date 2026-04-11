using Microsoft.EntityFrameworkCore;
 
var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=halisaha.db";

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
builder.Services.AddScoped<IMatchRepository, MatchRepository>();
builder.Services.AddScoped<MatchService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseCors("AllowAll");
app.UseSwagger();
app.UseSwaggerUI();

// Uygulama başlarken veritabanı dosyasını (halisaha.db) ve tabloları otomatik oluştur
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HalisahaDbContext>();
    db.Database.EnsureCreated();
    DatabaseInitializer.EnsureDatabaseSchema(db);
}

app.MapSystemEndpoints();
app.MapMatchEndpoints();

app.Run();
