using HoursTracker.Api.Data;

namespace HoursTracker.Api.Endpoints;

// The API speaks in hours and dollars; the database keeps minutes and cents.

public static class Money
{
    public static long ToCents(decimal dollars) => (long)Math.Round(dollars * 100m, MidpointRounding.AwayFromZero);
    public static decimal ToDollars(long cents) => cents / 100m;
    public static int ToMinutes(decimal hours) => (int)Math.Round(hours * 60m, MidpointRounding.AwayFromZero);
    public static decimal ToHours(long minutes) => Math.Round(minutes / 60m, 2);
}

public record PersonDto(int Id, string Name, string? Email, decimal DefaultRate, bool IsActive)
{
    public static PersonDto From(Person p) => new(p.Id, p.Name, p.Email, Money.ToDollars(p.DefaultRateCents), p.IsActive);
}
public record PersonInput(string Name, string? Email, decimal DefaultRate, bool IsActive = true);

public record ClientDto(int Id, string Name, string? Notes, bool IsActive)
{
    public static ClientDto From(Client c) => new(c.Id, c.Name, c.Notes, c.IsActive);
}
public record ClientInput(string Name, string? Notes, bool IsActive = true);

public record ProjectDto(int Id, int ClientId, string ClientName, string Name, decimal? Rate, bool BillableByDefault, bool IsActive)
{
    public static ProjectDto From(Project p) => new(
        p.Id, p.ClientId, p.Client?.Name ?? "", p.Name,
        p.RateCents is long r ? Money.ToDollars(r) : null,
        p.BillableByDefault, p.IsActive);
}
public record ProjectInput(int ClientId, string Name, decimal? Rate, bool BillableByDefault = true, bool IsActive = true);

public record TimeEntryDto(
    int Id, int PersonId, string PersonName, int ProjectId, string ProjectName, int ClientId, string ClientName,
    DateOnly Date, decimal Hours, string? Description, bool IsBillable, decimal? Rate, decimal Amount, bool IsInvoiced)
{
    public static TimeEntryDto From(TimeEntry t) => new(
        t.Id, t.PersonId, t.Person?.Name ?? "", t.ProjectId, t.Project?.Name ?? "",
        t.Project?.ClientId ?? 0, t.Project?.Client?.Name ?? "",
        t.Date, Money.ToHours(t.Minutes), t.Description, t.IsBillable,
        t.RateCents is long r ? Money.ToDollars(r) : null,
        Money.ToDollars(t.AmountCents), t.IsInvoiced);
}

/// <summary>
/// Hours can be fractional (1.25 = 1h15m). Leave Rate empty to use the project's
/// rate, or the person's rate when the project has none. Leave IsBillable empty to
/// use the project's default.
/// </summary>
public record TimeEntryInput(int PersonId, int ProjectId, DateOnly Date, decimal Hours, string? Description, bool? IsBillable, decimal? Rate);

public record MarkInvoicedInput(int[] Ids, bool Invoiced = true);

public record SummaryRow(string Key, int? Id, string Name, decimal TotalHours, decimal BillableHours, decimal NonBillableHours, decimal BillableAmount, decimal UninvoicedAmount, int Entries);
public record SummaryResult(string GroupBy, DateOnly? From, DateOnly? To, IReadOnlyList<SummaryRow> Rows, SummaryRow Total);
