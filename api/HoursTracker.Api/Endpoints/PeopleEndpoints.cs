using HoursTracker.Api.Data;
using Microsoft.EntityFrameworkCore;
using static HoursTracker.Api.Endpoints.Validation;

namespace HoursTracker.Api.Endpoints;

public static class PeopleEndpoints
{
    public static void MapPeople(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/people").WithTags("People");

        g.MapGet("/", async (HoursDbContext db, bool? includeInactive) =>
            await db.People
                .Where(p => includeInactive == true || p.IsActive)
                .OrderBy(p => p.Name)
                .Select(p => PersonDto.From(p))
                .ToListAsync());

        g.MapGet("/{id:int}", async (int id, HoursDbContext db) =>
            await db.People.FindAsync(id) is { } p ? Results.Ok(PersonDto.From(p)) : Results.NotFound());

        g.MapPost("/", async (PersonInput input, HoursDbContext db) =>
        {
            if (Check(input) is { } bad) return bad;
            var p = new Person
            {
                Name = input.Name.Trim(),
                Email = input.Email?.Trim(),
                DefaultRateCents = Money.ToCents(input.DefaultRate),
                IsActive = input.IsActive,
            };
            db.People.Add(p);
            await db.SaveChangesAsync();
            return Results.Created($"/api/people/{p.Id}", PersonDto.From(p));
        });

        g.MapPut("/{id:int}", async (int id, PersonInput input, HoursDbContext db) =>
        {
            if (Check(input) is { } bad) return bad;
            if (await db.People.FindAsync(id) is not { } p) return Results.NotFound();
            p.Name = input.Name.Trim();
            p.Email = input.Email?.Trim();
            p.DefaultRateCents = Money.ToCents(input.DefaultRate);
            p.IsActive = input.IsActive;
            await db.SaveChangesAsync();
            return Results.Ok(PersonDto.From(p));
        });

        g.MapDelete("/{id:int}", async (int id, HoursDbContext db) =>
        {
            if (await db.People.FindAsync(id) is not { } p) return Results.NotFound();
            if (await db.TimeEntries.AnyAsync(t => t.PersonId == id))
                return Results.Conflict(new { error = "This person has time entries. Mark them inactive instead." });
            db.People.Remove(p);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static IResult? Check(PersonInput i)
    {
        var errors = new List<(string, string)>();
        if (IsBlank(i.Name)) errors.Add(("name", "Name is required."));
        if (i.DefaultRate < 0) errors.Add(("defaultRate", "Rate can't be negative."));
        return errors.Count > 0 ? Problem(errors.ToArray()) : null;
    }
}
