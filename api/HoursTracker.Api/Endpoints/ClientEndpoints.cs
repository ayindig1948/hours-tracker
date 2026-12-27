using HoursTracker.Api.Data;
using Microsoft.EntityFrameworkCore;
using static HoursTracker.Api.Endpoints.Validation;

namespace HoursTracker.Api.Endpoints;

public static class ClientEndpoints
{
    public static void MapClientsAndProjects(this IEndpointRouteBuilder app)
    {
        var clients = app.MapGroup("/api/clients").WithTags("Clients");

        clients.MapGet("/", async (HoursDbContext db, bool? includeInactive) =>
            await db.Clients
                .Where(c => includeInactive == true || c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => ClientDto.From(c))
                .ToListAsync());

        clients.MapPost("/", async (ClientInput input, HoursDbContext db) =>
        {
            if (IsBlank(input.Name)) return Problem(("name", "Name is required."));
            var name = input.Name.Trim();
            if (await db.Clients.AnyAsync(c => c.Name == name))
                return Problem(("name", "A client with this name already exists."));
            var c = new Client { Name = name, Notes = input.Notes, IsActive = input.IsActive };
            db.Clients.Add(c);
            await db.SaveChangesAsync();
            return Results.Created($"/api/clients/{c.Id}", ClientDto.From(c));
        });

        clients.MapPut("/{id:int}", async (int id, ClientInput input, HoursDbContext db) =>
        {
            if (IsBlank(input.Name)) return Problem(("name", "Name is required."));
            if (await db.Clients.FindAsync(id) is not { } c) return Results.NotFound();
            var name = input.Name.Trim();
            if (await db.Clients.AnyAsync(x => x.Name == name && x.Id != id))
                return Problem(("name", "A client with this name already exists."));
            c.Name = name;
            c.Notes = input.Notes;
            c.IsActive = input.IsActive;
            await db.SaveChangesAsync();
            return Results.Ok(ClientDto.From(c));
        });

        clients.MapDelete("/{id:int}", async (int id, HoursDbContext db) =>
        {
            if (await db.Clients.FindAsync(id) is not { } c) return Results.NotFound();
            if (await db.Projects.AnyAsync(p => p.ClientId == id))
                return Results.Conflict(new { error = "This client has projects. Mark it inactive instead." });
            db.Clients.Remove(c);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        var projects = app.MapGroup("/api/projects").WithTags("Projects");

        projects.MapGet("/", async (HoursDbContext db, int? clientId, bool? includeInactive) =>
            await db.Projects.Include(p => p.Client)
                .Where(p => includeInactive == true || (p.IsActive && p.Client!.IsActive))
                .Where(p => clientId == null || p.ClientId == clientId)
                .OrderBy(p => p.Client!.Name).ThenBy(p => p.Name)
                .Select(p => ProjectDto.From(p))
                .ToListAsync());

        projects.MapPost("/", async (ProjectInput input, HoursDbContext db) =>
        {
            if (await CheckProject(input, null, db) is { } bad) return bad;
            var p = new Project
            {
                ClientId = input.ClientId,
                Name = input.Name.Trim(),
                RateCents = input.Rate is decimal r ? Money.ToCents(r) : null,
                BillableByDefault = input.BillableByDefault,
                IsActive = input.IsActive,
            };
            db.Projects.Add(p);
            await db.SaveChangesAsync();
            await db.Entry(p).Reference(x => x.Client).LoadAsync();
            return Results.Created($"/api/projects/{p.Id}", ProjectDto.From(p));
        });

        projects.MapPut("/{id:int}", async (int id, ProjectInput input, HoursDbContext db) =>
        {
            if (await db.Projects.FindAsync(id) is not { } p) return Results.NotFound();
            if (await CheckProject(input, id, db) is { } bad) return bad;
            p.ClientId = input.ClientId;
            p.Name = input.Name.Trim();
            p.RateCents = input.Rate is decimal r ? Money.ToCents(r) : null;
            p.BillableByDefault = input.BillableByDefault;
            p.IsActive = input.IsActive;
            await db.SaveChangesAsync();
            await db.Entry(p).Reference(x => x.Client).LoadAsync();
            return Results.Ok(ProjectDto.From(p));
        });

        projects.MapDelete("/{id:int}", async (int id, HoursDbContext db) =>
        {
            if (await db.Projects.FindAsync(id) is not { } p) return Results.NotFound();
            if (await db.TimeEntries.AnyAsync(t => t.ProjectId == id))
                return Results.Conflict(new { error = "This project has time entries. Mark it inactive instead." });
            db.Projects.Remove(p);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static async Task<IResult?> CheckProject(ProjectInput i, int? id, HoursDbContext db)
    {
        var errors = new List<(string, string)>();
        if (IsBlank(i.Name)) errors.Add(("name", "Name is required."));
        if (i.Rate < 0) errors.Add(("rate", "Rate can't be negative."));
        if (!await db.Clients.AnyAsync(c => c.Id == i.ClientId)) errors.Add(("clientId", "Client not found."));
        else if (!IsBlank(i.Name))
        {
            var name = i.Name.Trim();
            if (await db.Projects.AnyAsync(p => p.ClientId == i.ClientId && p.Name == name && p.Id != id))
                errors.Add(("name", "This client already has a project with this name."));
        }
        return errors.Count > 0 ? Problem(errors.ToArray()) : null;
    }
}
