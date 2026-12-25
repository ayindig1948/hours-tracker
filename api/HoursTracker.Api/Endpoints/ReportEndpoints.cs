using System.Globalization;
using System.Text;
using HoursTracker.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HoursTracker.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReports(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/reports").WithTags("Reports");

        // groupBy: person | client | project | day
        g.MapGet("/summary", async (HoursDbContext db, [AsParameters] EntryFilter filter, string? groupBy) =>
        {
            groupBy = (groupBy ?? "person").ToLowerInvariant();
            if (groupBy is not ("person" or "client" or "project" or "day"))
                return Validation.Problem(("groupBy", "Use person, client, project or day."));

            var entries = await filter.Apply(db.TimeEntries.AsNoTracking().WithNames()).ToListAsync();

            Func<TimeEntry, (string Key, int? Id, string Name)> keyOf = groupBy switch
            {
                "client" => t => ($"client:{t.Project!.ClientId}", t.Project!.ClientId, t.Project!.Client!.Name),
                "project" => t => ($"project:{t.ProjectId}", t.ProjectId, $"{t.Project!.Client!.Name} / {t.Project!.Name}"),
                "day" => t => ($"day:{t.Date:yyyy-MM-dd}", null, t.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                _ => t => ($"person:{t.PersonId}", t.PersonId, t.Person!.Name),
            };

            var rows = entries
                .GroupBy(keyOf)
                .Select(grp => Row(grp.Key.Key, grp.Key.Id, grp.Key.Name, grp))
                .OrderBy(r => groupBy == "day" ? r.Name : null)
                .ThenByDescending(r => groupBy == "day" ? 0 : r.TotalHours)
                .ThenBy(r => r.Name)
                .ToList();

            return Results.Ok(new SummaryResult(groupBy, filter.From, filter.To, rows, Row("total", null, "Total", entries)));
        });

        g.MapGet("/entries.csv", async (HoursDbContext db, [AsParameters] EntryFilter filter) =>
        {
            var entries = await filter.Apply(db.TimeEntries.AsNoTracking().WithNames())
                .OrderBy(t => t.Date).ThenBy(t => t.Id).ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Date,Person,Client,Project,Description,Hours,Billable,Rate,Amount,Invoiced");
            foreach (var t in entries)
            {
                var d = TimeEntryDto.From(t);
                sb.AppendJoin(',',
                    d.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Csv(d.PersonName), Csv(d.ClientName), Csv(d.ProjectName), Csv(d.Description),
                    d.Hours.ToString("0.00", CultureInfo.InvariantCulture),
                    d.IsBillable ? "Yes" : "No",
                    d.Rate?.ToString("0.00", CultureInfo.InvariantCulture) ?? "",
                    d.Amount.ToString("0.00", CultureInfo.InvariantCulture),
                    d.IsInvoiced ? "Yes" : "No");
                sb.AppendLine();
            }
            return Results.File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "time-entries.csv");
        });
    }

    private static SummaryRow Row(string key, int? id, string name, IEnumerable<TimeEntry> items)
    {
        var list = items.ToList();
        long total = list.Sum(t => (long)t.Minutes);
        long billable = list.Where(t => t.IsBillable).Sum(t => (long)t.Minutes);
        long amount = list.Sum(t => t.AmountCents);
        long uninvoiced = list.Where(t => !t.IsInvoiced).Sum(t => t.AmountCents);
        return new SummaryRow(key, id, name,
            Money.ToHours(total), Money.ToHours(billable), Money.ToHours(total - billable),
            Money.ToDollars(amount), Money.ToDollars(uninvoiced), list.Count);
    }

    // Quote a CSV field, and stop spreadsheet apps from running it as a formula.
    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
