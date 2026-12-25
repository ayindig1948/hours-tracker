using Microsoft.EntityFrameworkCore;

namespace HoursTracker.Api.Data;

/// <summary>Adds a few sample rows to an empty database (Development only).</summary>
public static class SeedData
{
    public static async Task EnsureSeededAsync(HoursDbContext db)
    {
        if (await db.People.AnyAsync()) return;

        var owner = new Person { Name = "Sample Owner", DefaultRateCents = 12500 };
        var dev = new Person { Name = "Sample Developer", DefaultRateCents = 8500 };

        var bakery = new Client { Name = "Sample Bakery" };
        var internalClient = new Client { Name = "Internal", Notes = "Non-billable office work" };

        var site = new Project { Client = bakery, Name = "Website upkeep", RateCents = 10000 };
        var app = new Project { Client = bakery, Name = "Ordering app" };
        var admin = new Project { Client = internalClient, Name = "Admin", BillableByDefault = false };

        db.AddRange(owner, dev, bakery, internalClient, site, app, admin);

        var today = DateOnly.FromDateTime(DateTime.Today);
        db.TimeEntries.AddRange(
            new TimeEntry { Person = owner, Project = site, Date = today.AddDays(-2), Minutes = 90, Description = "Fixed checkout bug", IsBillable = true, RateCents = 10000 },
            new TimeEntry { Person = owner, Project = app, Date = today.AddDays(-1), Minutes = 180, Description = "Order screen", IsBillable = true, RateCents = 12500 },
            new TimeEntry { Person = dev, Project = app, Date = today.AddDays(-1), Minutes = 240, Description = "API endpoints", IsBillable = true, RateCents = 8500 },
            new TimeEntry { Person = owner, Project = admin, Date = today, Minutes = 45, Description = "Bookkeeping", IsBillable = false });

        await db.SaveChangesAsync();
    }
}
