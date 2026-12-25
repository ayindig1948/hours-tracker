namespace HoursTracker.Api.Data;

// Money is stored as whole cents and time as whole minutes. That keeps every
// sum exact and works the same in SQLite, Cloudflare D1 or any other database.

public class Person
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Email { get; set; }

    /// <summary>Default billing rate for this person, in cents per hour.</summary>
    public long DefaultRateCents { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<TimeEntry> TimeEntries { get; set; } = new();
}

public class Client
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<Project> Projects { get; set; } = new();
}

public class Project
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public required string Name { get; set; }

    /// <summary>Optional project rate in cents per hour. Overrides the person's rate.</summary>
    public long? RateCents { get; set; }

    /// <summary>Whether new entries on this project start as billable.</summary>
    public bool BillableByDefault { get; set; } = true;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<TimeEntry> TimeEntries { get; set; } = new();
}

public class TimeEntry
{
    public int Id { get; set; }

    public int PersonId { get; set; }
    public Person? Person { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public DateOnly Date { get; set; }
    public int Minutes { get; set; }
    public string? Description { get; set; }
    public bool IsBillable { get; set; } = true;

    /// <summary>
    /// The rate (cents per hour) used for this entry. Filled in when the entry is
    /// saved, so later rate changes don't rewrite past bills. Null when not billable.
    /// </summary>
    public long? RateCents { get; set; }

    /// <summary>Set once this entry has been put on an invoice.</summary>
    public bool IsInvoiced { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Billable amount in cents (minutes * rate / 60, rounded).</summary>
    public long AmountCents => IsBillable && RateCents is long r
        ? (long)Math.Round(Minutes * r / 60m, MidpointRounding.AwayFromZero)
        : 0;
}
