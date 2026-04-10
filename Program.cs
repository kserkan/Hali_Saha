using System.IO;

var builder = WebApplication.CreateBuilder(args);

// Frontend'in (HTML) bu API'ye erişebilmesi için CORS izni veriyoruz
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyMethod()
                        .AllowAnyHeader());
});

var app = builder.Build();
app.UseCors("AllowAll");

// Verilerin kaydedileceği JSON dosyası
string dbPath = "match_db.json";

// 1. GET: Mevcut maç verilerini ve fotoğrafları getir
app.MapGet("/api/match", () =>
{
    if (File.Exists(dbPath))
    {
        var json = File.ReadAllText(dbPath);
        return Results.Text(json, "application/json");
    }
    return Results.NotFound(new { message = "Henüz kaydedilmiş bir maç yok." });
});

// 2. POST: Yeni maç verilerini ve fotoğrafları kaydet/güncelle
app.MapPost("/api/match", async (HttpContext context) =>
{
    using var reader = new StreamReader(context.Request.Body);
    var body = await reader.ReadToEndAsync();
    
    await File.WriteAllTextAsync(dbPath, body);
    return Results.Ok(new { message = "Maç başarıyla kaydedildi!" });
});

// 3. DELETE: Maçı sıfırla (Tahtayı temizle)
app.MapDelete("/api/match", () =>
{
    if (File.Exists(dbPath))
    {
        File.Delete(dbPath);
    }
    return Results.Ok(new { message = "Maç verileri silindi." });
});

app.Run();