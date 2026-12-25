using HoursTracker.Api.Data;
using Microsoft.EntityFrameworkCore;
using static HoursTracker.Api.Endpoints.Validation;

namespace HoursTracker.Api.Endpoints;

/// <summary>Filters shared by the entries list, the CSV export and the reports.</summary>
public record EntryFilter(int? PersonId, int? ClientId, int? ProjectId, DateOnly? From, DateOnly? To, bool? Billable, bool? Invoiced)
{
    public IQueryable<TimeEntry> Apply(IQueryable<TimeEntry> q)
    {
        if (PersonId is int pid) q = q.Where(t => t.PersonId == pid);
        if (ProjectId is int prj) q = q.Where(t => t.ProjectId == prj);
        if (ClientId is int cid) q = q.Where(t => t.Project!.ClientId == cid);
        if (From is DateOnly f) q = q.Where(t => t.Date >= f);
        if (To is DateOnly to) q = q.Where(t => t.Date <= to);
        if (Billable is bool b) q = q.Where(t => t.IsBillable == b);
        if (Invoiced is bool inv) q = q.Where(t => t.IsInvoiced == inv);
        return q;
    }
}

public static class EntryEndpoints
{
    public const int MaxMinutesPerEntry = 24 * 60;

    public static IQueryable<TimeEntry> WithNames(this IQueryable<TimeEntry> q) =>
        q.Include(t => t.Person).Include(t => t.Project).ThenInclude(p => p!.Client);

    public static void MapEntries(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/entries").WithTags("Time entries");

        g.MapGet("/", async (HoursDbContext db, [AsParameters] EntryFilter filter) =>
        {
            var list = await filter.Apply(db.TimeEntries.WithNames())
                .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
                .ToListAsync();
            return list.Select(TimeEntryDto.From);
        });

        g.MapGet("/{id:int}", async (int id, HoursDbContext db) =>
            await db.TimeEntries.WithNames().FirstOrDefaultAsync(t => t.Id == id) is { } t
                ? Results.Ok(TimeEntryDto.From(t))
                : Results.NotFound());

        g.MapPost("/", async (TimeEntryInput input, HoursDbContext db) =>
        {
            var (person, project, bad) = await Check(input, db);
            if (bad is not null) return bad;

            var entry = new TimeEntry { PersonId = input.PersonId, ProjectId = input.ProjectId, Date = input.Date };
            Apply(entry, input, person!, project!, resolveRate: true);
            db.TimeEntries.Add(entry);
            await db.SaveChangesAsync();
            return Results.Created($"/api/entries/{entry.Id}", TimeEntryDto.From(await Reload(db, entry.Id)));
        });

        g.MapPut("/{id:int}", async (int id, TimeEntryInput input, HoursDbContext db) =>
        {
            if (await db.TimeEntries.FindAsync(id) is not { } entry) return Results.NotFound();
            if (entry.IsInvoiced)
                return Results.Conflict(new { error = "This entry is already invoiced. Un-mark it first to change it." });

            var (person, project, bad) = await Check(input, db);
            if (bad is not null) return bad;

            // Re-pick the rate when who/what changed or the entry has none yet;
            // otherwise keep the rate it was saved with.
            var resolve = entry.PersonId != input.PersonId || entry.ProjectId != input.ProjectId || entry.RateCents is null;
            entry.PersonId = input.PersonId;
            entry.ProjectId = input.ProjectId;
            entry.Date = input.Date;
            Apply(entry, input, person!, project!, resolve);
            entry.UpdatedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(TimeEntryDto.From(await Reload(db, id)));
        });

        g.MapDelete("/{id:int}", async (int id, HoursDbContext db) =>
        {
            if (await db.TimeEntries.FindAsync(id) is not { } entry) return Results.NotFound();
            if (entry.IsInvoiced)
                return Results.Conflict(new { error = "This entry is already invoiced. Un-mark it first to delete it." });
            db.TimeEntries.Remove(entry);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapPost("/mark-invoiced", async (MarkInvoicedInput input, HoursDbContext db) =>
        {
            var ids = input.Ids ?? [];
            var entries = await db.TimeEntries.Where(t => ids.Contains(t.Id)).ToListAsync();
            foreach (var e in entries)
            {
                e.IsInvoiced = input.Invoiced;
                e.UpdatedUtc = DateTime.UtcNow;
            }
            await db.SaveChangesAsync();
            return Results.Ok(new { updated = entries.Count });
        });
    }

    private static async Task<TimeEntry> Reload(HoursDbContext db, int id) =>
        await db.TimeEntries.AsNoTracking().WithNames().FirstAsync(t => t.Id == id);

    private static void Apply(TimeEntry entry, TimeEntryInput input, Person person, Project project, bool resolveRate)
    {
        entry.Minutes = Money.ToMinutes(input.Hours);
        entry.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        entry.IsBillable = input.IsBillable ?? project.BillableByDefault;

        if (!entry.IsBillable)
            entry.RateCents = null;
        else if (input.Rate is decimal r)
            entry.RateCents = Money.ToCents(r);
        else if (resolveRate || entry.RateCents is null)
            entry.RateCents = project.RateCents ?? person.DefaultRateCents;
    }

    private static async Task<(Person?, Project?, IResult?)> Check(TimeEntryInput i, HoursDbContext db)
    {
        var errors = new List<(string, string)>();
        var person = await db.People.FindAsync(i.PersonId);
        var project = await db.Projects.FindAsync(i.ProjectId);
        if (person is null) errors.Add(("personId", "Person not found."));
        if (project is null) errors.Add(("projectId", "Project not found."));
        var minutes = Money.ToMinutes(i.Hours);
        if (minutes <= 0) errors.Add(("hours", "Hours must be more than zero."));
        if (minutes > MaxMinutesPerEntry) errors.Add(("hours", "An entry can't be more than 24 hours."));
        if (i.Date == default) errors.Add(("date", "Date is required."));
        if (i.Rate < 0) errors.Add(("rate", "Rate can't be negative."));
        return (person, project, errors.Count > 0 ? Problem(errors.ToArray()) : null);
    }
}
