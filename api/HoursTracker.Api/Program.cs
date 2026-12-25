using System.Text.Json.Serialization;
using HoursTracker.Api.Data;
using HoursTracker.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HoursDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("HoursTracker") ?? "Data Source=hours-tracker.db"));

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never);

builder.Services.AddProblemDetails();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors();

// Create or upgrade the SQLite database on start-up.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HoursDbContext>();
    await db.Database.MigrateAsync();
    if (app.Configuration.GetValue<bool>("SeedSampleData"))
        await SeedData.EnsureSeededAsync(db);
}

// When the React build is copied into wwwroot, the API serves it too (single deploy).
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapPeople();
app.MapClientsAndProjects();
app.MapEntries();
app.MapReports();

// Unknown /api routes get a real 404; every other path loads the React app.
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
