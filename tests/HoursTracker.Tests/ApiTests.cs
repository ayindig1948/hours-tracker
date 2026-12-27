using System.Net;
using System.Net.Http.Json;
using HoursTracker.Api.Endpoints;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HoursTracker.Tests;

/// <summary>Starts the real API against a throwaway SQLite file for each test class.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"hours-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:HoursTracker", $"Data Source={_dbPath};Pooling=False");
        builder.UseSetting("SeedSampleData", "false");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_dbPath); } catch { /* temp file */ }
    }
}

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _http = factory.CreateClient();

    private async Task<T> Post<T>(string url, object body)
    {
        var res = await _http.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    [Fact]
    public async Task Rates_fall_back_from_entry_to_project_to_person()
    {
        var person = await Post<PersonDto>("/api/people", new { name = "Rate Tester", defaultRate = 80m });
        var client = await Post<ClientDto>("/api/clients", new { name = "Rate Client" });
        var withRate = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "Has rate", rate = 120m });
        var noRate = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "No rate" });

        var a = await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = withRate.Id, date = "2026-12-01", hours = 1.5m });
        var b = await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = noRate.Id, date = "2026-12-01", hours = 2m });
        var c = await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = noRate.Id, date = "2026-12-01", hours = 1m, rate = 200m });

        Assert.Equal(120m, a.Rate); Assert.Equal(180m, a.Amount);
        Assert.Equal(80m, b.Rate); Assert.Equal(160m, b.Amount);
        Assert.Equal(200m, c.Rate); Assert.Equal(200m, c.Amount);
    }

    [Fact]
    public async Task Non_billable_entries_have_no_amount_and_summary_adds_up()
    {
        var person = await Post<PersonDto>("/api/people", new { name = "Summary Tester", defaultRate = 100m });
        var client = await Post<ClientDto>("/api/clients", new { name = "Summary Client" });
        var billable = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "Work" });
        var admin = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "Admin", billableByDefault = false });

        await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = billable.Id, date = "2026-11-02", hours = 2.25m });
        var nb = await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = admin.Id, date = "2026-11-03", hours = 1m });
        Assert.False(nb.IsBillable);
        Assert.Equal(0m, nb.Amount);

        var summary = await _http.GetFromJsonAsync<SummaryResult>($"/api/reports/summary?groupBy=person&personId={person.Id}");
        var row = Assert.Single(summary!.Rows);
        Assert.Equal(3.25m, row.TotalHours);
        Assert.Equal(2.25m, row.BillableHours);
        Assert.Equal(1m, row.NonBillableHours);
        Assert.Equal(225m, row.BillableAmount);
    }

    [Fact]
    public async Task Invoiced_entries_are_locked_until_unmarked()
    {
        var person = await Post<PersonDto>("/api/people", new { name = "Invoice Tester", defaultRate = 50m });
        var client = await Post<ClientDto>("/api/clients", new { name = "Invoice Client" });
        var project = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "Job" });
        var entry = await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = project.Id, date = "2026-10-10", hours = 1m });

        (await _http.PostAsJsonAsync("/api/entries/mark-invoiced", new { ids = new[] { entry.Id } })).EnsureSuccessStatusCode();
        var edit = new { personId = person.Id, projectId = project.Id, date = "2026-10-10", hours = 3m };
        Assert.Equal(HttpStatusCode.Conflict, (await _http.PutAsJsonAsync($"/api/entries/{entry.Id}", edit)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/entries/{entry.Id}")).StatusCode);

        (await _http.PostAsJsonAsync("/api/entries/mark-invoiced", new { ids = new[] { entry.Id }, invoiced = false })).EnsureSuccessStatusCode();
        var res = await _http.PutAsJsonAsync($"/api/entries/{entry.Id}", edit);
        res.EnsureSuccessStatusCode();
        Assert.Equal(3m, (await res.Content.ReadFromJsonAsync<TimeEntryDto>())!.Hours);
    }

    [Fact]
    public async Task Bad_input_is_rejected()
    {
        var res = await _http.PostAsJsonAsync("/api/entries", new { personId = 999, projectId = 999, date = "2026-10-10", hours = 30m });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Contains("personId", body);
        Assert.Contains("hours", body);
    }

    [Fact]
    public async Task People_with_entries_cannot_be_deleted()
    {
        var person = await Post<PersonDto>("/api/people", new { name = "Keep Me", defaultRate = 10m });
        var client = await Post<ClientDto>("/api/clients", new { name = "Keep Client" });
        var project = await Post<ProjectDto>("/api/projects", new { clientId = client.Id, name = "Keep Project" });
        await Post<TimeEntryDto>("/api/entries", new { personId = person.Id, projectId = project.Id, date = "2026-10-10", hours = 1m });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/people/{person.Id}")).StatusCode);
    }
}
